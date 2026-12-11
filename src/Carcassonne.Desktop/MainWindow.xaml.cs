using System.Windows;
using System.Windows.Media;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Board.CellSelected += position => Title = $"Каркассон — клетка ({position.X}, {position.Y})";
        Board.FeatureSelected += segment => Title = $"Каркассон — участок {segment.FeatureId} ({segment.Position.X}, {segment.Position.Y})";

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

        var city = new FeatureSegmentRef(new(0, 0), "city");
        var road = new FeatureSegmentRef(new(-1, 0), "road");
        Board.ShowFeatures(
            new Dictionary<FeatureSegmentRef, Point>
            {
                [city] = new(0.5, 0.22),
                [road] = new(0.84, 0.5),
                [new(new(0, 0), "road")] = new(0.84, 0.5),
                [new(new(0, 0), "field")] = new(0.5, 0.78)
            },
            [new("red", city), new("blue", road)],
            new Dictionary<string, Brush> { ["red"] = Brushes.Firebrick, ["blue"] = Brushes.RoyalBlue });
    }
}
