using System.Windows.Input;
using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

// Поле партии: плитки на столе, поворот плитки хода, клетки под неё и участки под фигурку.
public class FieldViewModel : ReactiveObject
{
    private readonly GameSnapshot _snapshot;
    private readonly Action<TilePlacement> _placeTile;
    private BoardPosition? _selectedCell;
    private FeatureSegmentRef? _selectedSegment;
    private int _rotation;

    public FieldViewModel(GameSnapshot snapshot, Action<TilePlacement> placeTile, BoardSelection? selection = null)
        : this(snapshot, placeTile, selection, snapshot.FindLegalPlacements())
    {
    }

    internal FieldViewModel(GameSnapshot snapshot, Action<TilePlacement> placeTile, BoardSelection? selection,
        IReadOnlyList<TilePlacement>? placements)
    {
        _snapshot = snapshot;
        _placeTile = placeTile;
        IsSearchingPlacements = placements is null;
        Placements = placements ?? [];
        AvailableSegments = snapshot.FindAvailableMeeplePlacements();
        CanRotate = !IsSearchingPlacements && Tile?.CanRotate() == true;

        _rotation = Placements.Count == 0 ? 0 : Placements.Min(p => p.RotationDegrees);
        if (selection is not null)
        {
            if (CanRotate && selection.Rotation is 0 or 90 or 180 or 270)
                _rotation = selection.Rotation;
            if (selection.Cell is { } cell && Cells.Contains(cell))
                _selectedCell = cell;
            if (selection.Segment is { } segment && AvailableSegments.Contains(segment))
                _selectedSegment = segment;
        }

        PlaceTile = ReactiveCommand.Create(PlaceSelected, this.WhenAnyValue(field => field.HasSelection));
        RotateTile = ReactiveCommand.Create(Rotate, this.WhenAnyValue(field => field.CanRotate));
    }

    public event Action? Redraw;

    public IReadOnlyDictionary<BoardPosition, TileDefinition> Tiles => _snapshot.Board;
    public TileDefinition? Tile => _snapshot.CurrentTile;

    // В руке это повёрнутая плитка хода, после размещения — уже выложенная.
    public TileDefinition? RotatedTile => _snapshot.CurrentTile is { } tile
        ? tile.Rotate(_rotation)
        : _snapshot.PlacedTile;

    public int Rotation => _rotation;
    public IReadOnlyList<TilePlacement> Placements { get; }
    public bool IsSearchingPlacements { get; }
    public bool CanDiscardTile => Tile is not null && !IsSearchingPlacements && Placements.Count == 0;
    public IReadOnlyList<BoardPosition> Cells =>
        [.. Placements.Where(placement => placement.RotationDegrees == _rotation).Select(placement => placement.Position)];

    // Участки выложенной плитки, на которые текущий игрок вправе поставить фигурку.
    public IReadOnlyList<FeatureSegmentRef> AvailableSegments { get; }
    public IReadOnlyList<MeeplePlacement> Meeples => _snapshot.Meeples;
    public BoardPosition? PlacedCell => _snapshot.PlacedTilePosition;
    public TilePlacement? Selected =>
        _selectedCell is BoardPosition cell ? new TilePlacement(cell, _rotation) : null;

    public bool HasSelection => _selectedCell is not null;
    public FeatureSegmentRef? SelectedSegment => _selectedSegment;
    public bool HasSelectedSegment => _selectedSegment is not null;
    public bool CanRotate { get; }
    public string PlacementText
    {
        get
        {
            if (IsSearchingPlacements || CanDiscardTile)
                return string.Empty;
            if (Selected is { } placement)
                return $"Клетка ({placement.Position.X}, {placement.Position.Y}), поворот {placement.RotationDegrees}°";
            if (SelectedSegment is { } segment)
                return $"Фигурка: {SegmentName(segment)}";
            if (AvailableSegments.Count > 0)
                return "Выбери участок на плите";
            if (PlacedCell is { } placed)
                return $"Плитка выложена: ({placed.X}, {placed.Y})";
            if (_snapshot.Phase == TurnPhase.Finished)
                return "Плитки закончились";
            if (Cells.Count == 0)
                return $"Поворот {_rotation}° — некуда поставить";
            return CanRotate ? $"Поворот {_rotation}° — выбери клетку" : "Выбери клетку";
        }
    }

    public ICommand PlaceTile { get; }
    public ICommand RotateTile { get; }

    public void Select(BoardPosition cell)
    {
        BoardPosition? next = Cells.Contains(cell) ? cell : null;
        if (next is null && _selectedCell is null && _selectedSegment is null)
            return;

        _selectedSegment = null;
        _selectedCell = next;
        NotifySelection();
    }

    // Выбирает участок под фигурку.
    public void Select(FeatureSegmentRef segment)
    {
        if (!AvailableSegments.Contains(segment) || _selectedSegment == segment)
            return;

        _selectedSegment = segment;
        NotifySelection();
    }

    public void Rotate()
    {
        if (!CanRotate)
            return;

        _rotation = (_rotation + 90) % 360;

        if (_selectedCell is BoardPosition cell && !Cells.Contains(cell))
            _selectedCell = null;

        NotifySelection();
    }

    // Участок называется так же, как его видит игрок на плите.
    private string SegmentName(FeatureSegmentRef segment) =>
        _snapshot.PlacedTile!.Features.First(feature => feature.Id == segment.FeatureId).Type switch
        {
            TileFeatureType.Road => "дорога",
            TileFeatureType.City => "город",
            TileFeatureType.Field => "поле",
            TileFeatureType.Monastery => "монастырь",
            _ => "участок"
        };

    private void PlaceSelected()
    {
        if (Selected is TilePlacement placement)
            _placeTile(placement);
    }

    private void NotifySelection()
    {
        this.RaisePropertyChanged(nameof(Selected));
        this.RaisePropertyChanged(nameof(HasSelection));
        this.RaisePropertyChanged(nameof(SelectedSegment));
        this.RaisePropertyChanged(nameof(HasSelectedSegment));
        this.RaisePropertyChanged(nameof(RotatedTile));
        this.RaisePropertyChanged(nameof(Cells));
        this.RaisePropertyChanged(nameof(PlacementText));
        Redraw?.Invoke();
    }
}
