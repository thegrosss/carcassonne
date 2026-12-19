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

// Задача 3: очки за завершённую дорогу.
public class RoadScoringTests
{
    // Завершённая дорога из пяти плиток: тупик, три прямые, тупик.
    private static BoardFeatureGraph CompletedFiveTileRoad() => Graph(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(0, 2), Rotated(SampleTiles.RoadEnd, 2)));

    // Незавершённая дорога: последний конец выходит в пустую клетку.
    private static BoardFeatureGraph UnfinishedRoad() => Graph(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad));

    // Замкнутый цикл из четырёх дуг.
    private static BoardFeatureGraph CompletedLoop() => Graph(
        (new(0, 0), Rotated(SampleTiles.CurvedRoad, 2)),
        (new(1, 0), Rotated(SampleTiles.CurvedRoad, 3)),
        (new(1, 1), SampleTiles.CurvedRoad),
        (new(0, 1), Rotated(SampleTiles.CurvedRoad, 1)));

    // Завершённая дорога и рядом отдельная незавершённая, пристроенная к полю.
    private static BoardFeatureGraph CompletedRoadWithSideRoad() => Graph(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(0, 2), Rotated(SampleTiles.RoadEnd, 2)),
        (new(1, -2), SampleTiles.StraightRoad),
        (new(1, -1), SampleTiles.StraightRoad));

    [Fact]
    public void AFollowerPlacedOnTheCompletingTileScoresImmediately()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        var segment = Road(new(0, 0));
        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], segment.Position, segment).IsAllowed);
        MeeplePlacement onRoad = Meeple(First, segment);

        RoadScoreResult result = RoadScoring.Score(graph, segment, [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(5, result.TileCount);

        Assert.Equal(new PlayerScore(First.Id, 5, 1), Assert.Single(result.Scorers));

        Assert.Equal(new[] { onRoad }, result.MeeplesToReturn);
    }

    [Fact]
    public void CompletedRoadWithoutMeeplesAwardsNoPoints()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), []);

        Assert.True(result.IsCompleted);
        Assert.Equal(5, result.TileCount);
        Assert.Empty(result.Scorers);
        Assert.False(result.HasScorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void UnfinishedRoadIsNotScored()
    {
        BoardFeatureGraph graph = UnfinishedRoad();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, 0)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), [onRoad]);

        Assert.False(result.IsCompleted);
        Assert.Empty(result.Scorers);
        // Фигурка остаётся на дороге до её завершения.
        Assert.Empty(result.MeeplesToReturn);
    }

    [Theory]
    [InlineData("first", "first", "second", "first", 2)]
    [InlineData("first", "second", null, "first,second", 1)]
    [InlineData("first", "second", "third", "first,second,third", 1)]
    public void MajorityAndTiesAwardFullPoints(string a, string b, string? c, string winners, int majority)
    {
        var placements = new List<MeeplePlacement> { new(a, Road(new(0, -1))), new(b, Road(new(0, 1))) };
        if (c is not null)
            placements.Add(new(c, Road(new(0, 0))));

        var result = RoadScoring.Score(CompletedFiveTileRoad(), Road(new(0, 0)), placements);
        var expected = winners.Split(',').Select(id => new PlayerScore(id, 5, majority));
        Assert.Equal(expected, result.Scorers);
        Assert.Equal(placements, result.MeeplesToReturn);
        var remaining = placements.Except(result.MeeplesToReturn).ToArray();
        Assert.Equal(First.MeepleSupply - placements.Count(p => p.PlayerId == First.Id),
            MeeplePlacementValidator.CountAvailableMeeples(placements, First));
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, First));
        Assert.Equal(Second.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, Second));
    }

    [Theory]
    [InlineData(0, 0, "east-field")]
    [InlineData(1, -1, "road")]
    public void OnlyTheOccupiedRoadScoresAndReturnsItsMeeple(int x, int y, string otherFeature)
    {
        var graph = CompletedRoadWithSideRoad();
        var owner = Meeple(First, Road(new(0, -1)));
        var other = Meeple(Second, new FeatureSegmentRef(new(x, y), otherFeature));
        var result = RoadScoring.Score(graph, Road(new(0, 0)), [owner, other]);

        Assert.Equal(new PlayerScore(First.Id, 5, 1), Assert.Single(result.Scorers));
        Assert.Equal(owner, Assert.Single(result.MeeplesToReturn));
    }

    [Fact]
    public void LoopRoadScoresOnePointPerTile()
    {
        BoardFeatureGraph graph = CompletedLoop();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, 0)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(4, result.TileCount);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(4, scorer.Points);
    }

    public static TheoryData<TileDefinition, string> RoadEnds => new()
    {
        { SampleTiles.Crossroads, "road-north" },
        { SampleTiles.RoadEndAtCity, "road" },
        { Rotated(SampleTiles.MonasteryWithRoad, 2), "road" }
    };

    [Theory]
    [MemberData(nameof(RoadEnds))]
    public void RoadScoresWhenItReachesAnEnd(TileDefinition end, string featureId)
    {
        var graph = Graph((new(0, -2), SampleTiles.RoadEnd), (new(0, -1), SampleTiles.StraightRoad), (new(0, 0), end));
        var robber = Meeple(First, Road(new(0, -1)));
        var result = RoadScoring.Score(graph, Road(new(0, 0), featureId), [robber]);
        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(3, Assert.Single(result.Scorers).Points);
        Assert.Equal(robber, Assert.Single(result.MeeplesToReturn));
    }

    [Fact]
    public void AFollowerCannotBeAddedToARoadOccupiedByAnotherPlayer()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement secondMeeple = Meeple(Second, Road(new(0, -1)));
        MeeplePlacement[] placements = [secondMeeple];

        // Дорога уже занята: поставить вторую фигурку на завершающую плитку нельзя,
        // поэтому очки достаются владельцу существующей фигурки.
        MeeplePlacementResult placement =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 0), Road(new(0, 0)));

        Assert.Equal(MeeplePlacementError.FeatureOccupied, placement.Error);

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        Assert.Equal(Second.Id, Assert.Single(result.Scorers).PlayerId);
        Assert.Equal(5, Assert.Single(result.Scorers).Points);
    }

    [Fact]
    public void UnknownSegmentAndNullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();

        Assert.Throws<ArgumentException>(() => RoadScoring.Score(graph, Road(new(9, 9)), []));
        Assert.Throws<ArgumentNullException>(() => RoadScoring.Score(null!, Road(new(0, 0)), []));
        Assert.Throws<ArgumentNullException>(() =>
            RoadScoring.Score(graph, Road(new(0, 0)), null!));
    }
}
