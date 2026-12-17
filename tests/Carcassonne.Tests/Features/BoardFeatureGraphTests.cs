using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Features;

// Общие свойства графа связности: он не привязан к дорогам и позже используется
// для городов и полей.
public class BoardFeatureGraphTests
{
    [Fact]
    public void FieldsOnTheSameSideOfTheRoadStayConnectedAcrossTiles()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, -1), SampleTiles.StraightRoad)));

        FeatureGroup west = graph.GetGroup(new(new(0, 0), "west-field"));
        FeatureGroup east = graph.GetGroup(new(new(0, 0), "east-field"));

        Assert.Equal(
            new[]
            {
                new FeatureSegmentRef(new(0, -1), "west-field"),
                new FeatureSegmentRef(new(0, 0), "west-field")
            },
            west.Segments);
        Assert.Equal(
            new[]
            {
                new FeatureSegmentRef(new(0, -1), "east-field"),
                new FeatureSegmentRef(new(0, 0), "east-field")
            },
            east.Segments);
        Assert.NotSame(west, east);
    }

    [Fact]
    public void TwoFieldsOnOneTileAreNotMerged()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad)));

        FeatureGroup west = graph.GetGroup(new(new(0, 0), "west-field"));
        FeatureGroup east = graph.GetGroup(new(new(0, 0), "east-field"));

        Assert.Equal(1, west.SegmentCount);
        Assert.Equal(1, east.SegmentCount);
        Assert.NotSame(west, east);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "east-field"), west.Segments);
    }

    [Fact]
    public void CitySegmentsConnectAcrossTilesByMatchingExits()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.SplitCities),
            (new(0, -1), SampleTiles.SplitCities)));

        FeatureGroup northCity = graph.GetGroup(new(new(0, 0), "north-city"));

        Assert.Equal(TileFeatureType.City, northCity.Type);
        Assert.Equal(2, northCity.SegmentCount);
        Assert.Equal(2, northCity.TileCount);
        Assert.Contains(new FeatureSegmentRef(new(0, -1), "south-city"), northCity.Segments);
        Assert.Empty(northCity.OpenExits);
        Assert.True(northCity.IsComplete);
        Assert.Equal(3, graph.GetGroups(TileFeatureType.City).Count);
    }

    [Fact]
    public void GetAllGroupsPartitionsEverySegmentOfTheBoard()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Crossroads)));

        IReadOnlyList<FeatureGroup> groups = graph.GetAllGroups();

        Assert.Equal(8, groups.Count);
        Assert.Equal(4, groups.Count(group => group.Type == TileFeatureType.Road));
        Assert.Equal(4, groups.Count(group => group.Type == TileFeatureType.Field));
        Assert.Equal(graph.SegmentCount, groups.Sum(group => group.SegmentCount));
        Assert.Equal(groups.Count, groups.Select(group => group.Key).Distinct().Count());
        Assert.Equal(8, graph.GetSegmentsAt(new BoardPosition(0, 0)).Count);
    }

    [Fact]
    public void GetGroupsAtReturnsEveryObjectOfATile()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Crossroads)));

        IReadOnlyList<FeatureGroup> groups = graph.GetGroupsAt(new BoardPosition(0, 0));

        Assert.Equal(8, groups.Count);
        Assert.Equal(
            new[] { "road-east", "road-north", "road-south", "road-west" },
            groups.Where(group => group.Type == TileFeatureType.Road)
                .Select(group => group.Key.FeatureId)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray());
        Assert.Empty(graph.GetGroupsAt(new BoardPosition(7, 7)));
        Assert.Empty(graph.GetSegmentsAt(new BoardPosition(7, 7)));
    }

    [Fact]
    public void GetAllGroupsIncludesGroupsFoundEarlierByGetGroup()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad),
            (new(5, 0), SampleTiles.StraightRoad)));

        FeatureGroup knownRoad = graph.GetGroup(new(new(0, 0), "road"));

        IReadOnlyList<FeatureGroup> groups = graph.GetAllGroups();

        Assert.Equal(2, knownRoad.SegmentCount);
        Assert.Contains(knownRoad, groups);
        Assert.Equal(2, groups.Count(group => group.Type == TileFeatureType.Road));
        Assert.Equal(graph.SegmentCount, groups.Sum(group => group.SegmentCount));
    }

    [Fact]
    public void EmptyBoardHasNoGroups()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create());

        Assert.Equal(0, graph.SegmentCount);
        Assert.Empty(graph.GetAllGroups());
        Assert.Empty(graph.GetGroups(TileFeatureType.Road));
    }

    [Fact]
    public void OpenExitsPointAtTheSegmentTheyBelongTo()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad)));

        FeatureGroup road = graph.GetGroup(new(new(0, 0), "road"));

        Assert.Equal(2, road.SegmentCount);
        FeatureExitRef openExit = Assert.Single(road.OpenExits);
        Assert.Equal(new FeatureSegmentRef(new(0, 0), "road"), openExit.Segment);
        Assert.Equal(TileSide.South, openExit.Exit.Side);
        Assert.Equal(EdgeSlot.Center, openExit.Exit.Slot);
        Assert.False(road.IsComplete);
    }
}
