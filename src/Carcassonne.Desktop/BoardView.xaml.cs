using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

public partial class BoardView : UserControl
{
    private const double TileSize = TileArtwork.Size;
    private const double FeatureMarkerSize = 24;
    private readonly MatrixTransform boardTransform = new();
    private readonly Dictionary<BoardPosition, (TileDefinition Tile, Canvas Layer)> featureLayers = new();
    private readonly Dictionary<BoardPosition, Border> placementCells = new();
    private TileDefinition? placementTile;
    private BoardPosition topLeftCell;
    private Point? dragPoint;
    private Border? previewHighlight;
    private Grid? pendingPreview;

    public event Action<BoardPosition>? CellSelected;
    public event Action<FeatureSegmentRef>? FeatureSelected;

    public BoardView()
    {
        InitializeComponent();
        BoardCanvas.RenderTransform = boardTransform;
    }

    public void ShowTiles(IReadOnlyDictionary<BoardPosition, TileDefinition> tiles)
    {
        ClearPreview();
        pendingPreview = null;
        placementCells.Clear();
        placementTile = null;
        featureLayers.Clear();
        BoardCanvas.Children.Clear();
        BoardCanvas.Width = 0;
        BoardCanvas.Height = 0;
        topLeftCell = default;
        if (tiles.Count == 0)
            return;

        topLeftCell = new BoardPosition(
            tiles.Keys.Min(position => position.X),
            tiles.Keys.Min(position => position.Y));

        BoardCanvas.Width = (tiles.Keys.Max(position => position.X) - (double)topLeftCell.X + 1) * TileSize;
        BoardCanvas.Height = (tiles.Keys.Max(position => position.Y) - (double)topLeftCell.Y + 1) * TileSize;

        foreach (var (position, tile) in tiles)
        {
            Grid tileView = CreateTile(tile);
            var layer = new Canvas();
            tileView.Children.Add(layer);
            featureLayers.Add(position, (tile, layer));
            AddToCell(tileView, position);
        }
    }

    public void ShowFeatures(
        IReadOnlyDictionary<FeatureSegmentRef, Point> featureAnchors,
        IReadOnlyList<MeeplePlacement> meeples,
        IReadOnlyDictionary<string, Brush> playerColors,
        FeatureSegmentRef? selected = null)
    {
        var playersBySegment = meeples.ToDictionary(meeple => meeple.Segment, meeple => meeple.PlayerId);

        foreach (var (position, tileView) in featureLayers)
        {
            tileView.Layer.Children.Clear();
            foreach (TileFeature feature in tileView.Tile.Features)
            {
                var segment = new FeatureSegmentRef(position, feature.Id);
                if (!featureAnchors.TryGetValue(segment, out Point anchor))
                    continue;

                bool chosen = segment == selected;
                var marker = new Border
                {
                    Width = FeatureMarkerSize,
                    Height = FeatureMarkerSize,
                    Background = chosen ? Brushes.Gold : Brushes.FloralWhite,
                    BorderBrush = chosen ? Brushes.SaddleBrown : Brushes.SlateGray,
                    BorderThickness = new Thickness(chosen ? 3 : 1),
                    CornerRadius = new CornerRadius(FeatureMarkerSize / 2),
                    Cursor = Cursors.Hand,
                    Tag = segment,
                    ToolTip = feature.Id
                };

                if (playersBySegment.TryGetValue(segment, out string? playerId))
                {
                    Brush color = playerColors.TryGetValue(playerId, out Brush? brush) ? brush : Brushes.DarkSlateGray;
                    marker.Child = CreateMeeple(color);
                }

                Canvas.SetLeft(marker, anchor.X * TileSize - FeatureMarkerSize / 2);
                Canvas.SetTop(marker, anchor.Y * TileSize - FeatureMarkerSize / 2);
                tileView.Layer.Children.Add(marker);
            }
        }
    }

    private static Grid CreateMeeple(Brush color)
    {
        var figure = new Grid { IsHitTestVisible = false };
        figure.Children.Add(new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = color,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        });
        figure.Children.Add(new Polygon
        {
            Points = new PointCollection { new(7, 9), new(15, 9), new(20, 20), new(2, 20) },
            Fill = color
        });
        return figure;
    }

    // Плитка уже повёрнута, поэтому во всех подсвеченных клетках она показывается одинаково.
    public void ShowPlacements(TileDefinition? tile, IReadOnlyList<BoardPosition> cells)
    {
        ClearPreview();
        foreach (Border highlight in placementCells.Values)
            BoardCanvas.Children.Remove(highlight);

        placementCells.Clear();
        placementTile = tile;
        if (tile is null)
            return;

        foreach (BoardPosition cell in cells.Distinct())
        {
            var highlight = new Border
            {
                Width = TileSize,
                Height = TileSize,
                Background = Brushes.LightCyan,
                BorderBrush = Brushes.Teal,
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false
            };
            placementCells.Add(cell, highlight);
            AddToCell(highlight, cell);
        }
    }

    public void PreviewPlacementAt(Point point)
    {
        if (GetCellAt(point) is not BoardPosition cell ||
            placementTile is not { } tile ||
            !placementCells.TryGetValue(cell, out Border? highlight))
        {
            ClearPreview();
            return;
        }

        if (previewHighlight == highlight)
            return;

        ClearPreview();
        Grid preview = CreateTile(tile, TileSize - 2);
        preview.Opacity = 0.7;
        highlight.Child = preview;
        previewHighlight = highlight;
    }

    private void ClearPreview()
    {
        if (previewHighlight is null)
            return;

        previewHighlight.Child = null;
        previewHighlight = null;
    }

    // Плитка занимает клетку целиком, как и выложенная, поэтому рисунок и рамка не съезжают.
    public void ShowPendingPlacement(BoardPosition position, TileDefinition tile)
    {
        ClearPendingPlacement();

        Grid pending = CreateTile(tile);
        pending.Opacity = 0.9;
        pending.Children.Add(new Border
        {
            BorderBrush = Brushes.Goldenrod,
            BorderThickness = new Thickness(2),
            IsHitTestVisible = false
        });
        pendingPreview = pending;
        AddToCell(pending, position);
    }

    public void ClearPendingPlacement()
    {
        if (pendingPreview is null)
            return;

        BoardCanvas.Children.Remove(pendingPreview);
        pendingPreview = null;
    }

    public void CenterOn(BoardPosition position)
    {
        if (!(ActualWidth > 0) || !(ActualHeight > 0) || !(BoardCanvas.Width > 0) || !(BoardCanvas.Height > 0))
            return;

        var center = new Point(
            (position.X - (double)topLeftCell.X + 0.5) * TileSize,
            (position.Y - (double)topLeftCell.Y + 0.5) * TileSize);

        // Холст выровнен по центру, а разметка после смены размера поля ещё старая,
        // поэтому его место на экране считаем сами.
        var origin = new Point(
            (ActualWidth - BoardCanvas.Width) / 2,
            (ActualHeight - BoardCanvas.Height) / 2);
        Point scaled = boardTransform.Matrix.Transform(center);
        Point onScreen = new(origin.X + scaled.X, origin.Y + scaled.Y);

        // Сдвиг поля задаётся в точках экрана, поэтому масштаб тут не участвует.
        Pan(new Vector(ActualWidth / 2 - onScreen.X, ActualHeight / 2 - onScreen.Y));
    }

    private void AddToCell(FrameworkElement element, BoardPosition position)
    {
        Canvas.SetLeft(element, (position.X - (double)topLeftCell.X) * TileSize);
        Canvas.SetTop(element, (position.Y - (double)topLeftCell.Y) * TileSize);
        BoardCanvas.Children.Add(element);
    }

    public void ZoomAt(Point point, int wheelDelta)
    {
        Matrix matrix = boardTransform.Matrix;
        double steps = (double)wheelDelta / Mouse.MouseWheelDeltaForOneLine;
        double scale = Math.Clamp(matrix.M11 * Math.Pow(1.2, steps), 0.5, 3);
        double factor = scale / matrix.M11;

        Point local = TranslatePoint(point, BoardCanvas);
        matrix.ScaleAtPrepend(factor, factor, local.X, local.Y);
        boardTransform.Matrix = matrix;
    }

    public void Pan(Vector offset)
    {
        Matrix matrix = boardTransform.Matrix;
        matrix.Translate(offset.X, offset.Y);
        boardTransform.Matrix = matrix;
    }

    public void SelectCellAt(Point point)
    {
        if (GetCellAt(point) is not BoardPosition position)
            return;

        FeatureSegmentRef? feature = GetFeatureAt(point);
        CellSelected?.Invoke(position);
        if (feature is FeatureSegmentRef segment)
            FeatureSelected?.Invoke(segment);
    }

    private FeatureSegmentRef? GetFeatureAt(Point point)
    {
        DependencyObject? hit = VisualTreeHelper.HitTest(this, point)?.VisualHit;
        while (hit is not null && hit != this)
        {
            if (hit is Border { Tag: FeatureSegmentRef segment })
                return segment;

            hit = VisualTreeHelper.GetParent(hit);
        }

        return null;
    }

    private BoardPosition? GetCellAt(Point point)
    {
        Point local = TranslatePoint(point, BoardCanvas);
        double x = topLeftCell.X + Math.Floor(local.X / TileSize);
        double y = topLeftCell.Y + Math.Floor(local.Y / TileSize);

        if (x is >= int.MinValue and <= int.MaxValue && y is >= int.MinValue and <= int.MaxValue)
            return new BoardPosition((int)x, (int)y);

        return null;
    }

    private void OnBoardMouseWheel(object sender, MouseWheelEventArgs e)
    {
        Point current = e.GetPosition(this);
        ZoomAt(current, e.Delta);
        if (dragPoint is null)
            PreviewPlacementAt(current);

        e.Handled = true;
    }

    private void OnBoardMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Right && CaptureMouse())
        {
            dragPoint = e.GetPosition(this);
            ClearPreview();
            e.Handled = true;
        }
        else if (e.ChangedButton == MouseButton.Left && dragPoint is null)
        {
            SelectCellAt(e.GetPosition(this));
            e.Handled = true;
        }
    }

    private void OnBoardMouseMove(object sender, MouseEventArgs e)
    {
        Point current = e.GetPosition(this);
        if (dragPoint is Point previous)
        {
            Pan(current - previous);
            dragPoint = current;
            return;
        }

        PreviewPlacementAt(current);
    }

    private void OnBoardMouseLeave(object sender, MouseEventArgs e)
    {
        ClearPreview();
    }

    private void OnBoardMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Right || dragPoint is null)
            return;

        ReleaseMouseCapture();
        if (IsMouseOver)
            PreviewPlacementAt(e.GetPosition(this));

        e.Handled = true;
    }

    private void OnBoardLostMouseCapture(object sender, MouseEventArgs e)
    {
        dragPoint = null;
    }

    private static Grid CreateTile(TileDefinition tile, double size = TileSize)
    {
        var tileView = new Grid
        {
            Width = size,
            Height = size
        };

        tileView.Children.Add(new TileArtwork(tile) { IsHitTestVisible = false });

        return tileView;
    }
}
