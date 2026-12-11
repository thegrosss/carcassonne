using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

public partial class BoardView : UserControl
{
    private const double TileSize = 96;
    private readonly MatrixTransform boardTransform = new();
    private BoardPosition topLeftCell;
    private Point? dragPoint;

    public event Action<BoardPosition>? CellSelected;

    public BoardView()
    {
        InitializeComponent();
        BoardCanvas.RenderTransform = boardTransform;
    }

    public void ShowTiles(IReadOnlyDictionary<BoardPosition, TileDefinition> tiles)
    {
        BoardCanvas.Children.Clear();
        BoardCanvas.Width = 0;
        BoardCanvas.Height = 0;
        topLeftCell = default;
        if (tiles.Count == 0)
            return;

        topLeftCell = new BoardPosition(
            tiles.Keys.Min(position => position.X),
            tiles.Keys.Min(position => position.Y));

        foreach (var (position, tile) in tiles)
        {
            double left = (position.X - (double)topLeftCell.X) * TileSize;
            double top = (position.Y - (double)topLeftCell.Y) * TileSize;
            Grid tileView = CreateTile(position, tile);

            Canvas.SetLeft(tileView, left);
            Canvas.SetTop(tileView, top);
            BoardCanvas.Children.Add(tileView);
            BoardCanvas.Width = Math.Max(BoardCanvas.Width, left + TileSize);
            BoardCanvas.Height = Math.Max(BoardCanvas.Height, top + TileSize);
        }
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
        Point local = TranslatePoint(point, BoardCanvas);
        double x = topLeftCell.X + Math.Floor(local.X / TileSize);
        double y = topLeftCell.Y + Math.Floor(local.Y / TileSize);

        if (x is >= int.MinValue and <= int.MaxValue && y is >= int.MinValue and <= int.MaxValue)
            CellSelected?.Invoke(new BoardPosition((int)x, (int)y));
    }

    private void OnBoardMouseWheel(object sender, MouseWheelEventArgs e)
    {
        ZoomAt(e.GetPosition(this), e.Delta);
        e.Handled = true;
    }

    private void OnBoardMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Right && CaptureMouse())
        {
            dragPoint = e.GetPosition(this);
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
        if (dragPoint is not Point previous)
            return;

        Point current = e.GetPosition(this);
        Pan(current - previous);
        dragPoint = current;
    }

    private void OnBoardMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Right || dragPoint is null)
            return;

        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void OnBoardLostMouseCapture(object sender, MouseEventArgs e)
    {
        dragPoint = null;
    }

    private static Grid CreateTile(BoardPosition position, TileDefinition tile)
    {
        var tileView = new Grid
        {
            Width = TileSize - 2,
            Height = TileSize - 2,
            Margin = new Thickness(1),
            Background = Brushes.FloralWhite
        };

        tileView.Children.Add(CreateEdge(tile.GetSide(TileSide.North), HorizontalAlignment.Center, VerticalAlignment.Top));
        tileView.Children.Add(CreateEdge(tile.GetSide(TileSide.East), HorizontalAlignment.Right, VerticalAlignment.Center));
        tileView.Children.Add(CreateEdge(tile.GetSide(TileSide.South), HorizontalAlignment.Center, VerticalAlignment.Bottom));
        tileView.Children.Add(CreateEdge(tile.GetSide(TileSide.West), HorizontalAlignment.Left, VerticalAlignment.Center));
        tileView.Children.Add(new TextBlock
        {
            Text = $"({position.X}, {position.Y})",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = Brushes.DarkSlateGray,
            FontSize = 16
        });

        return tileView;
    }

    private static Border CreateEdge(TileTerrain terrain, HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        bool horizontalEdge = horizontal == HorizontalAlignment.Center;
        return new Border
        {
            Width = horizontalEdge ? 44 : 8,
            Height = horizontalEdge ? 8 : 44,
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            Background = terrain switch
            {
                TileTerrain.City => Brushes.IndianRed,
                TileTerrain.Road => Brushes.BurlyWood,
                _ => Brushes.DarkOliveGreen
            }
        };
    }
}
