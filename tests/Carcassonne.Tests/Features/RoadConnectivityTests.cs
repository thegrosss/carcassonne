using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Features;

// Задача 1: связность участков одной дороги.
public class RoadConnectivityTests
{
    private static readonly FeatureSegmentRef OriginRoad = new(new BoardPosition(0, 0), "road");

    [Fact]
    public void ConnectedRoadSegmentsFormOneRoad()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad),
            (new(0, 2), SampleTiles.StraightRoad)));

        FeatureGroup road = graph.GetGroup(OriginRoad);

        Assert.Equal(TileFeatureType.Road, road.Type);
        Assert.Equal(3, road.SegmentCount);
        Assert.Equal(3, road.TileCount);
        Assert.Equal(
            new[]
            {
                new FeatureSegmentRef(new(0, 0), "road"),
                new FeatureSegmentRef(new(0, 1), "road"),
                new FeatureSegmentRef(new(0, 2), "road")
            },
            road.Segments);
        Assert.Same(road, graph.GetGroup(new FeatureSegmentRef(new(0, 2), "road")));
    }

    [Fact]
    public void IndependentRoadsStaySeparateObjects()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad),
            (new(5, 0), SampleTiles.StraightRoad),
            (new(5, 1), SampleTiles.StraightRoad)));

        FeatureGroup first = graph.GetGroup(OriginRoad);
        FeatureGroup second = graph.GetGroup(new FeatureSegmentRef(new(5, 0), "road"));

        Assert.NotSame(first, second);
        Assert.Equal(2, first.SegmentCount);
        Assert.Equal(2, second.SegmentCount);
        Assert.DoesNotContain(new FeatureSegmentRef(new(5, 0), "road"), first.Segments);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "road"), second.Segments);
        Assert.Equal(2, graph.GetGroups(TileFeatureType.Road).Count);
    }

    [Fact]
    public void CrossroadsKeepsEveryBranchAsItsOwnRoad()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Crossroads)));

        IReadOnlyList<FeatureGroup> roads = graph.GetGroups(TileFeatureType.Road);

        Assert.Equal(4, roads.Count);
        Assert.All(roads, road => Assert.Equal(1, road.SegmentCount));
        Assert.All(roads, road => Assert.Equal(1, road.TileCount));
        Assert.All(roads, road => Assert.Single(road.OpenExits));

        FeatureGroup north = graph.GetGroup(new(new(0, 0), "road-north"));
        FeatureGroup east = graph.GetGroup(new(new(0, 0), "road-east"));
        FeatureGroup south = graph.GetGroup(new(new(0, 0), "road-south"));
        FeatureGroup west = graph.GetGroup(new(new(0, 0), "road-west"));

        Assert.NotSame(north, east);
        Assert.NotSame(north, south);
        Assert.NotSame(north, west);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "road-east"), north.Segments);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "road-south"), north.Segments);
        Assert.Equal(
            new[] { "road-east", "road-north", "road-south", "road-west" },
            roads.Select(road => road.Key.FeatureId).OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void RoadAttachedToACrossroadsDoesNotJoinTheOtherBranches()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Crossroads),
            (new(0, -1), SampleTiles.StraightRoad),
            (new(1, 0), FeatureGraphTestBoard.Rotated(SampleTiles.StraightRoad, 1))));

        FeatureGroup northBranch = graph.GetGroup(new(new(0, 0), "road-north"));
        FeatureGroup eastBranch = graph.GetGroup(new(new(0, 0), "road-east"));
        FeatureGroup southBranch = graph.GetGroup(new(new(0, 0), "road-south"));
        FeatureGroup westBranch = graph.GetGroup(new(new(0, 0), "road-west"));

        Assert.Equal(2, northBranch.SegmentCount);
        Assert.Contains(new FeatureSegmentRef(new(0, -1), "road"), northBranch.Segments);
        Assert.Equal(2, eastBranch.SegmentCount);
        Assert.Contains(new FeatureSegmentRef(new(1, 0), "road"), eastBranch.Segments);

        Assert.NotSame(northBranch, eastBranch);
        Assert.DoesNotContain(new FeatureSegmentRef(new(1, 0), "road"), northBranch.Segments);
        Assert.Equal(1, southBranch.SegmentCount);
        Assert.Equal(1, westBranch.SegmentCount);
        Assert.Equal(4, graph.GetGroups(TileFeatureType.Road).Count);
    }

    [Fact]
    public void TwoRoadsOnOneTileAreNotMerged()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), FeatureGraphTestBoard.TwoRoadEnds)));

        IReadOnlyList<FeatureGroup> roads = graph.GetGroups(TileFeatureType.Road);

        Assert.Equal(2, roads.Count);
        Assert.All(roads, road => Assert.Equal(1, road.SegmentCount));
        Assert.All(roads, road => Assert.Single(road.OpenExits));

        FeatureGroup north = graph.GetGroup(new(new(0, 0), "road-north"));
        FeatureGroup south = graph.GetGroup(new(new(0, 0), "road-south"));

        Assert.NotSame(north, south);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "road-south"), north.Segments);
    }

    [Fact]
    public void RoadIsCompleteWhenBothEndsReachARoadEndTile()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad),
            (new(0, 2), FeatureGraphTestBoard.Rotated(SampleTiles.RoadEnd, 2))));

        FeatureGroup road = graph.GetGroup(OriginRoad);

        Assert.Equal(4, road.SegmentCount);
        Assert.Equal(4, road.TileCount);
        Assert.Empty(road.OpenExits);
        Assert.True(road.IsComplete);
        Assert.Single(graph.GetGroups(TileFeatureType.Road));
    }

    [Fact]
    public void RoadWithOpenEndsIsIncomplete()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad)));

        FeatureGroup road = graph.GetGroup(OriginRoad);

        Assert.Equal(1, road.SegmentCount);
        Assert.False(road.IsComplete);
        Assert.Equal(
            new[] { TileSide.North, TileSide.South },
            road.OpenExits.Select(openExit => openExit.Exit.Side).ToArray());
    }

    [Fact]
    public void LoopOfCurvedRoadsIsComplete()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 2)),
            (new(1, 0), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 3)),
            (new(1, 1), SampleTiles.CurvedRoad),
            (new(0, 1), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 1))));

        FeatureGroup road = graph.GetGroup(new(new(0, 0), "road"));

        Assert.Equal(4, road.SegmentCount);
        Assert.Equal(4, road.TileCount);
        Assert.Empty(road.OpenExits);
        Assert.True(road.IsComplete);
        Assert.Single(graph.GetGroups(TileFeatureType.Road));
    }

    [Fact]
    public void RoadDoesNotConnectToAFieldOnlyNeighbor()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, -1), SampleTiles.Monastery)));

        FeatureGroup road = graph.GetGroup(OriginRoad);

        Assert.Equal(1, road.SegmentCount);
        Assert.Equal(2, road.OpenExits.Count);
        Assert.False(road.IsComplete);
    }

    [Fact]
    public void RoadDoesNotConnectToACityExitOfTheSameSide()
    {
        var allCity = new TileDefinition(
            "test-all-city",
            TileTerrain.City, TileTerrain.City, TileTerrain.City, TileTerrain.City,
            new TileFeature("city", TileFeatureType.City,
                new FeatureExit(TileSide.North), new FeatureExit(TileSide.East),
                new FeatureExit(TileSide.South), new FeatureExit(TileSide.West)));

        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, -1), allCity)));

        FeatureGroup road = graph.GetGroup(OriginRoad);
        FeatureGroup city = graph.GetGroup(new(new(0, -1), "city"));

        Assert.Equal(1, road.SegmentCount);
        Assert.Equal(2, road.OpenExits.Count);
        Assert.Equal(1, city.SegmentCount);
        Assert.NotSame(road, city);
    }

    [Fact]
    public void RoadSegmentsOfOneRoadAreIdentifiedIndividually()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad)));

        var first = new FeatureSegmentRef(new(0, 0), "road");
        var second = new FeatureSegmentRef(new(0, 1), "road");

        Assert.True(graph.Contains(first));
        Assert.True(graph.Contains(second));
        Assert.NotEqual(first, second);

        FeatureGroup road = graph.GetGroup(first);
        Assert.True(road.Contains(first));
        Assert.True(road.Contains(second));
        Assert.Same(road, graph.GetGroup(second));
    }

    [Fact]
    public void UnknownSegmentIsRejected()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad)));

        Assert.False(graph.TryGetGroup(new FeatureSegmentRef(new(9, 9), "road"), out FeatureGroup? missingOnBoard));
        Assert.Null(missingOnBoard);
        Assert.False(graph.TryGetGroup(new FeatureSegmentRef(new(0, 0), "missing"), out FeatureGroup? missingFeature));
        Assert.Null(missingFeature);
        Assert.Throws<ArgumentException>(() => graph.GetGroup(new FeatureSegmentRef(new(0, 0), "missing")));
        Assert.Throws<ArgumentException>(() => graph.GetGroup(new BoardPosition(0, 0), "missing"));
    }
}
