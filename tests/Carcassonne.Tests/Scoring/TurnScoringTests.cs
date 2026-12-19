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
    private static GameBoard FullRing()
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
    public void CollectsOnlyTheCompletedFeatureTouchingThePlacedTile()
    {
        // Две завершённые дороги из трёх плиток: выложена плитка только первой.
        GameBoard graph = Graph(
            (new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), Rotated(SampleTiles.RoadEnd, 2)),
            (new(5, 0), SampleTiles.RoadEnd),
            (new(5, 1), SampleTiles.StraightRoad),
            (new(5, 2), Rotated(SampleTiles.RoadEnd, 2)));

        FeatureScoreResult result = AssertScore<RoadGroup>(
            Assert.Single(new FeatureScoring(graph, []).CompletedAt(new BoardPosition(0, 0))));

        Assert.Equal(3, result.Feature.TileCount);
        Assert.Contains(new FeatureSegmentRef(new(0, 0), "road"), result.Feature.Segments);
        Assert.DoesNotContain(new FeatureSegmentRef(new(5, 1), "road"), result.Feature.Segments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CollectsAMonasteryCompletedByThePlacedTile(int placedX)
    {
        GameBoard graph = FullRing();
        MeeplePlacement monk = Meeple(First, new FeatureSegmentRef(new BoardPosition(0, 0), "monastery"));

        IReadOnlyList<FeatureScoreResult> results =
            new FeatureScoring(graph, [monk]).CompletedAt(new BoardPosition(placedX, 0));

        FeatureScoreResult result = AssertScore<MonasteryGroup>(Assert.Single(results));
        Assert.True(result.IsCompleted);
        Assert.Equal(8, ((MonasteryGroup)result.Feature).SurroundingTileCount);
        Assert.Equal(9, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { monk }, result.MeeplesToReturn);
    }

    [Fact]
    public void IgnoresUnfinishedFeaturesAndMeeplesOnFields()
    {
        // Дорога ещё открыта с двух концов, а на поле стоит крестьянин: очков в ходу нет.
        GameBoard graph = Graph(
            (new(0, 0), SampleTiles.StraightRoad),
            (new(0, 1), SampleTiles.StraightRoad));
        MeeplePlacement farmer = Meeple(First, new FeatureSegmentRef(new(0, 0), "west-field"));

        Assert.Empty(new FeatureScoring(graph, [farmer]).CompletedAt(new BoardPosition(0, 0)));
    }

    [Fact]
    public void CompletedFeatureWithoutMeeplesHasNoScorers()
    {
        GameBoard graph = FullRing();

        FeatureScoreResult result = Assert.Single(
            new FeatureScoring(graph, []).CompletedAt(new BoardPosition(0, 0)));

        Assert.True(result.IsCompleted);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.MeeplesToReturn);
    }
}
