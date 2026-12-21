using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop.Views;

public partial class GameScreenView : UserControl
{
    private GameScreenViewModel? _screen;
    private FieldViewModel? _field;

    public GameScreenView()
    {
        InitializeComponent();
        Board.CellSelected += cell => _field?.Select(cell);
        Board.FeatureSelected += segment => _field?.Select(segment);
        DataContextChanged += (_, _) => Attach();
        Loaded += (_, _) =>
        {
            if ((_field?.PlacedCell ?? _field?.Selected?.Position) is { } position)
                Board.CenterOn(position);
        };
    }

    private void Attach()
    {
        if (_screen is not null)
            _screen.Refreshed -= ShowField;

        _field = null;
        _screen = DataContext as GameScreenViewModel;
        if (_screen is null)
            return;

        _screen.Refreshed += ShowField;
        ShowField();
    }

    private void ShowField()
    {
        if (_screen is null)
            return;

        bool newField = _field != _screen.Field;
        _field = _screen.Field;
        var tile = _field.RotatedTile;
        TileHost.Content = tile is null ? null : new TileArtwork(tile);
        Board.ShowTiles(_field.Tiles);
        Board.ShowPlacements(tile, _field.Cells);
        if (_field.Selected is { } placement && tile is not null)
            Board.ShowPendingPlacement(placement.Position, tile);

        ShowFigures(_field, _screen.PlayerColors);
        if (newField && _field.PlacedCell is BoardPosition placed)
            Board.CenterOn(placed);
    }

    private void ShowFigures(FieldViewModel field, IReadOnlyDictionary<string, Brush> playerColors)
    {
        HashSet<FeatureSegmentRef> visibleSegments = [.. field.AvailableSegments,
            .. field.Meeples.Select(meeple => meeple.Segment)];
        Dictionary<FeatureSegmentRef, Point> anchors = [];
        foreach (var (position, tile) in field.Tiles)
        {
            foreach (var (segment, point) in FeatureAnchors.For(position, tile))
            {
                if (visibleSegments.Contains(segment))
                    anchors.Add(segment, point);
            }
        }

        Board.ShowFeatures(anchors, field.Meeples, playerColors, field.SelectedSegment);
    }
}
