using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

public partial class BoardView : UserControl
{
    private const double TileSize = 96;

    public BoardView()
    {
        InitializeComponent();
    }

    public void ShowTiles(IReadOnlyDictionary<BoardPosition, TileDefinition> tiles)
    {
        BoardCanvas.Children.Clear();
        BoardCanvas.Width = 0;
        BoardCanvas.Height = 0;
        if (tiles.Count == 0)
            return;

        int minX = tiles.Keys.Min(position => position.X);
        int minY = tiles.Keys.Min(position => position.Y);

        foreach (var (position, tile) in tiles)
        {
            double left = (position.X - (double)minX) * TileSize;
            double top = (position.Y - (double)minY) * TileSize;
            Grid tileView = CreateTile(position, tile);

            Canvas.SetLeft(tileView, left);
            Canvas.SetTop(tileView, top);
            BoardCanvas.Children.Add(tileView);
            BoardCanvas.Width = Math.Max(BoardCanvas.Width, left + TileSize);
            BoardCanvas.Height = Math.Max(BoardCanvas.Height, top + TileSize);
        }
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
