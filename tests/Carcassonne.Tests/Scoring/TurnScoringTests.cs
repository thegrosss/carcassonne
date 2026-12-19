using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Xunit;

namespace Carcassonne.Tests.Scoring;

// Подблок 3.5: подбор очков за объекты, которые завершились выложенной плиткой.
public class TurnScoringTests
{
    // Монастырь в (0, 0) и восемь монастырей вокруг него: полное окружение.
    private static BoardFeatureGraph FullRing()
    {
        var tiles = new List<(BoardPosition Position, TileDefinition Tile)>
        {
            (new BoardPosition(0, 0), SampleTiles.Monastery)
        };

        foreach (BoardPosition neighbor in BoardGeometry.GetSurroundingPositions(new BoardPosition(0, 0)))
            tiles.Add((neighbor, SampleTiles.Monastery));

        return Graph([.. tiles]);
    }

    [Fact]
    public void CollectsACompletedRoadTouchingThePlacedTile()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), Rotated(SampleTiles.RoadEnd, 2)));
        MeeplePlacement robber = Meeple(First, Road(new(0, 0)));

        IReadOnlyList<FeatureScoreResult> results =
            TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), [robber]);

        RoadScoreResult result = Assert.IsType<RoadScoreResult>(Assert.Single(results));
        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(3, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { robber }, result.MeeplesToReturn);
    }

    [Fact]
    public void CollectsOnlyTheCompletedFeatureTouchingThePlacedTile()
    {
        // Две завершённые дороги из трёх плиток: выложена плитка только первой.
        BoardFeatureGraph graph = Graph(
            (new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), Rotated(SampleTiles.RoadEnd, 2)),
            (new(5, 0), SampleTiles.RoadEnd),
            (new(5, 1), SampleTiles.StraightRoad),
            (new(5, 2), Rotated(SampleTiles.RoadEnd, 2)));

        RoadScoreResult result = Assert.IsType<RoadScoreResult>(
            Assert.Single(TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), [])));

        Assert.Equal(3, result.TileCount);
        Assert.Contains(new FeatureSegmentRef(new(0, 0), "road"), result.Road.Segments);
        Assert.DoesNotContain(new FeatureSegmentRef(new(5, 1), "road"), result.Road.Segments);
    }

    [Fact]
    public void CollectsACompletedCityWithAPennant()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, -1), Rotated(SampleTiles.CityEnd, 2)),
            (new(0, 0), SampleTiles.CityEndWithPennant));
        MeeplePlacement knight = Meeple(First, City(new(0, 0)));

        IReadOnlyList<FeatureScoreResult> results =
            TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), [knight]);

        CityScoreResult result = Assert.IsType<CityScoreResult>(Assert.Single(results));
        Assert.True(result.IsCompleted);
        Assert.Equal(2, result.TileCount);
        Assert.Equal(1, result.PennantCount);
        Assert.Equal(6, Assert.Single(result.Scorers).Points);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CollectsAMonasteryCompletedByThePlacedTile(int placedX)
    {
        BoardFeatureGraph graph = FullRing();
        MeeplePlacement monk = Meeple(First, new FeatureSegmentRef(new BoardPosition(0, 0), "monastery"));

        IReadOnlyList<FeatureScoreResult> results =
            TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(placedX, 0), [monk]);

        MonasteryScoreResult result = Assert.IsType<MonasteryScoreResult>(Assert.Single(results));
        Assert.True(result.IsCompleted);
        Assert.Equal(8, result.SurroundingTileCount);
        Assert.Equal(9, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { monk }, result.MeeplesToReturn);
    }

    [Fact]
    public void IgnoresMonasteriesThatAreNotYetSurrounded()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.Monastery),
            (new(0, 1), SampleTiles.Monastery));
        MeeplePlacement monk = Meeple(First, new FeatureSegmentRef(new BoardPosition(0, 0), "monastery"));

        Assert.Empty(TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 1), [monk]));
    }

    [Fact]
    public void IgnoresUnfinishedFeaturesAndMeeplesOnFields()
    {
        // Дорога ещё открыта с двух концов, а на поле стоит крестьянин: очков в ходу нет.
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad));
        MeeplePlacement farmer = Meeple(First, new FeatureSegmentRef(new(0, 0), "west-field"));

        Assert.Empty(TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), [farmer]));
    }

    [Fact]
    public void ReturnsNothingForACellWithoutATile()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.Monastery));

        Assert.Empty(TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(9, 9), []));
    }

    [Fact]
    public void CompletedFeatureWithoutMeeplesHasNoScorers()
    {
        BoardFeatureGraph graph = FullRing();

        FeatureScoreResult result = Assert.Single(
            TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), []));

        Assert.True(result.IsCompleted);
        Assert.False(result.HasScorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void RejectsNullArguments()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.Monastery));

        Assert.Throws<ArgumentNullException>(() =>
            TurnScoring.CollectCompletedFeatures(null!, new BoardPosition(0, 0), []));
        Assert.Throws<ArgumentNullException>(() =>
            TurnScoring.CollectCompletedFeatures(graph, new BoardPosition(0, 0), null!));
    }
}
