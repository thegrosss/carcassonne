using System.Windows;
using System.Windows.Controls;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;
using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop.Views;

public partial class GameScreenView : UserControl
{
    private GameScreenViewModel? screen;
    private FieldViewModel? field;

    public GameScreenView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach();
        Loaded += (_, _) =>
        {
            if ((field?.PlacedCell ?? field?.Selected?.Position) is { } position)
                Board.CenterOn(position);
        };
    }

    private void Attach()
    {
        if (screen is not null)
            screen.Refreshed -= ShowScreen;

        if (field is not null)
            field.Redraw -= ShowField;

        Board.CellSelected -= SelectCell;
        Board.FeatureSelected -= SelectFeature;

        screen = DataContext as GameScreenViewModel;
        if (screen is null)
        {
            field = null;
            return;
        }

        screen.Refreshed += ShowScreen;
        Board.CellSelected += SelectCell;
        Board.FeatureSelected += SelectFeature;
        ShowScreen();
    }

    private void ShowScreen()
    {
        if (screen is null)
            return;

        if (!ReferenceEquals(field, screen.Field))
        {
            if (field is not null)
                field.Redraw -= ShowField;

            field = screen.Field;
            field.Redraw += ShowField;
        }

        ShowField();

        if (field.PlacedCell is BoardPosition placed)
            Board.CenterOn(placed);
    }

    private void ShowField()
    {
        if (field is null)
            return;

        ShowTileOfTheTurn();
        Board.ShowTiles(field.Tiles);
        Board.ShowPlacements(field.RotatedTile, field.Cells);
        ShowSelection();
        ShowFigures();
    }

    // Маркеры участков: где можно поставить фигурку и где фигурки уже стоят.
    private void ShowFigures()
    {
        if (field is null || screen is null)
            return;

        FieldViewModel current = field;
        var anchors = new Dictionary<FeatureSegmentRef, Point>();
        var perCell = new Dictionary<BoardPosition, IReadOnlyDictionary<FeatureSegmentRef, Point>>();

        foreach (FeatureSegmentRef segment in current.AvailableSegments)
            Add(segment);

        foreach (MeeplePlacement meeple in current.Meeples)
            Add(meeple.Segment);

        Board.ShowFeatures(anchors, current.Meeples, screen.PlayerColors, current.SelectedSegment);

        void Add(FeatureSegmentRef segment)
        {
            if (anchors.ContainsKey(segment))
                return;

            if (!perCell.TryGetValue(segment.Position, out IReadOnlyDictionary<FeatureSegmentRef, Point>? points))
            {
                if (!current.Tiles.TryGetValue(segment.Position, out TileDefinition? tile))
                    return;

                points = FeatureAnchors.For(segment.Position, tile);
                perCell.Add(segment.Position, points);
            }

            if (points.TryGetValue(segment, out Point point))
                anchors.Add(segment, point);
        }
    }

    private void ShowTileOfTheTurn() =>
        TileHost.Content = field?.RotatedTile is { } tile ? new TileArtwork(tile) : null;

    private void ShowSelection()
    {
        if (field?.Selected is TilePlacement placement && field.RotatedTile is { } tile)
            Board.ShowPendingPlacement(placement.Position, tile);
        else
            Board.ClearPendingPlacement();
    }

    private void SelectCell(BoardPosition cell) => field?.Select(cell);

    private void SelectFeature(FeatureSegmentRef segment) => field?.Select(segment);
}
