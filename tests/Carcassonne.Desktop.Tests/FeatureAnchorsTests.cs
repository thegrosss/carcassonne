using System.Windows;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Desktop.Tests;

public class FeatureAnchorsTests
{
    [Fact]
    public void EveryFeatureOfEverySampleTileGetsAPointInsideTheTile()
    {
        foreach (TileDefinition tile in Samples())
        {
            IReadOnlyDictionary<FeatureSegmentRef, Point> anchors = FeatureAnchors.For(new(0, 0), tile);

            Assert.Equal(tile.Features.Count, anchors.Count);
            Assert.All(anchors, anchor => Assert.Equal(new BoardPosition(0, 0), anchor.Key.Position));
            Assert.All(anchors.Values, point =>
            {
                Assert.InRange(point.X, 0.1, 0.9);
                Assert.InRange(point.Y, 0.1, 0.9);
            });
        }
    }

    [Fact]
    public void TheMonasteryStaysInTheMiddleAndTheFieldStepsAside()
    {
        IReadOnlyDictionary<FeatureSegmentRef, Point> anchors = FeatureAnchors.For(new(0, 0), SampleTiles.Monastery);

        Assert.Equal(new Point(0.5, 0.5), anchors[new(new(0, 0), "monastery")]);
        Assert.NotEqual(new Point(0.5, 0.5), anchors[new(new(0, 0), "field")]);
    }

    [Fact]
    public void TheCrossroadsPutsRoadsNearTheEdgesAndFieldsInTheCorners()
    {
        IReadOnlyDictionary<FeatureSegmentRef, Point> anchors = FeatureAnchors.For(new(0, 0), SampleTiles.Crossroads);

        static Point At(IReadOnlyDictionary<FeatureSegmentRef, Point> map, string id) =>
            map[new(new(0, 0), id)];

        Assert.Equal(8, anchors.Count);
        Assert.True(At(anchors, "road-north").Y < 0.3, "дорога на север должна быть у верхнего края");
        Assert.True(At(anchors, "road-west").X < 0.3, "дорога на запад должна быть у левого края");
        Assert.True(At(anchors, "north-west-field").X < 0.4 && At(anchors, "north-west-field").Y < 0.4);
        Assert.True(At(anchors, "south-east-field").X > 0.6 && At(anchors, "south-east-field").Y > 0.6);
    }

    [Fact]
    public void TheStraightRoadRunsThroughTheMiddleAndItsFieldsSitOnTheSides()
    {
        IReadOnlyDictionary<FeatureSegmentRef, Point> anchors = FeatureAnchors.For(new(0, 0), SampleTiles.StraightRoad);

        Assert.Equal(new Point(0.5, 0.5), anchors[new(new(0, 0), "road")]);
        Assert.True(anchors[new(new(0, 0), "west-field")].X < 0.4);
        Assert.True(anchors[new(new(0, 0), "east-field")].X > 0.6);
    }

    [Fact]
    public void MarkersOfOneTileDoNotSitOnTopOfEachOther()
    {
        foreach (TileDefinition tile in Samples())
        {
            Point[] points = [.. FeatureAnchors.For(new(0, 0), tile).Values];

            for (int first = 0; first < points.Length; first++)
            {
                for (int second = first + 1; second < points.Length; second++)
                {
                    double dx = points[first].X - points[second].X;
                    double dy = points[first].Y - points[second].Y;
                    Assert.True(
                        Math.Sqrt((dx * dx) + (dy * dy)) > 0.2,
                        $"{tile.Id}: маркеры {first} и {second} стоят слишком близко");
                }
            }
        }
    }

    private static TileDefinition[] Samples() =>
    [
        SampleTiles.StartingTile, SampleTiles.StraightRoad, SampleTiles.RoadEnd, SampleTiles.CurvedRoad,
        SampleTiles.Crossroads, SampleTiles.CityEnd, SampleTiles.CityEndWithPennant, SampleTiles.CityAcross,
        SampleTiles.SplitCities, SampleTiles.RoadEndAtCity, SampleTiles.MonasteryWithRoad, SampleTiles.Monastery
    ];
}