using System.Windows;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Board.CellSelected += position => Title = $"Каркассон — клетка ({position.X}, {position.Y})";

        Board.ShowTiles(new Dictionary<BoardPosition, TileDefinition>
        {
            [new(0, 0)] = SampleTiles.StartingTile,
            [new(-1, 0)] = TileRotation.Rotate(SampleTiles.StraightRoad, 90),
            [new(0, -1)] = TileRotation.Rotate(SampleTiles.CityEnd, 180),
            [new(1, 0)] = TileRotation.Rotate(SampleTiles.CurvedRoad, 270)
        });

        Board.ShowPlacements(SampleTiles.RoadEnd,
        [
            new(new(-2, 0), 270),
            new(new(0, -2), 90),
            new(new(1, 1), 180),
            new(new(2, 0), 0)
        ]);
    }
}
