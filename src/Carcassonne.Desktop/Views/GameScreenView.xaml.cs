using System.Windows;
using System.Windows.Controls;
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
            _screen.Refreshed -= ShowScreen;

        if (_field is not null)
            _field.Redraw -= ShowField;

        _field = null;
        _screen = DataContext as GameScreenViewModel;
        if (_screen is null)
            return;

        _screen.Refreshed += ShowScreen;
        ShowScreen();
    }

    private void ShowScreen()
    {
        if (_screen is null)
            return;

        if (!ReferenceEquals(_field, _screen.Field))
        {
            if (_field is not null)
                _field.Redraw -= ShowField;

            _field = _screen.Field;
            _field.Redraw += ShowField;
        }

        ShowField();

        if (_field.PlacedCell is BoardPosition placed)
            Board.CenterOn(placed);
    }

    private void ShowField()
    {
        if (_field is null)
            return;

        var tile = _field.RotatedTile;
        TileHost.Content = tile is null ? null : new TileArtwork(tile);
        Board.ShowTiles(_field.Tiles);
        Board.ShowPlacements(tile, _field.Cells);
        if (_field.Selected is { } placement && tile is not null)
            Board.ShowPendingPlacement(placement.Position, tile);

        ShowFigures();
    }

    private void ShowFigures()
    {
        var current = _field!;
        var segments = current.AvailableSegments.Concat(current.Meeples.Select(meeple => meeple.Segment)).ToHashSet();
        Dictionary<FeatureSegmentRef, Point> anchors = [];
        foreach (var (position, tile) in current.Tiles)
        {
            foreach (var (segment, point) in FeatureAnchors.For(position, tile))
            {
                if (segments.Contains(segment))
                    anchors.Add(segment, point);
            }
        }

        Board.ShowFeatures(anchors, current.Meeples, _screen!.PlayerColors, current.SelectedSegment);
    }
}
