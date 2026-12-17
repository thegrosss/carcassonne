using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using Xunit;

namespace Carcassonne.Tests.Scoring;

// Задача 3: очки за завершённую дорогу.
public class RoadScoringTests
{
    private static readonly Player First = new("first");
    private static readonly Player Second = new("second");
    private static readonly Player Third = new("third");

    // Завершённая дорога из пяти плиток: тупик, три прямые, тупик.
    private static BoardFeatureGraph CompletedFiveTileRoad() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(0, 2), FeatureGraphTestBoard.Rotated(SampleTiles.RoadEnd, 2))));

    // Незавершённая дорога: последний конец выходит в пустую клетку.
    private static BoardFeatureGraph UnfinishedRoad() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad)));

    // Замкнутый цикл из четырёх дуг.
    private static BoardFeatureGraph CompletedLoop() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, 0), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 2)),
        (new(1, 0), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 3)),
        (new(1, 1), SampleTiles.CurvedRoad),
        (new(0, 1), FeatureGraphTestBoard.Rotated(SampleTiles.CurvedRoad, 1))));

    // Дорога, упирающаяся в перекрёсток с одного конца и в тупик с другого.
    private static BoardFeatureGraph RoadEndedByCrossroads() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.Crossroads)));

    // Дорога, упирающаяся в город с одного конца и в тупик с другого.
    private static BoardFeatureGraph RoadEndedByCity() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.RoadEndAtCity)));

    // Дорога, упирающаяся в монастырь с одного конца и в тупик с другого.
    private static BoardFeatureGraph RoadEndedByMonastery() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, 0), SampleTiles.MonasteryWithRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(0, 2), FeatureGraphTestBoard.Rotated(SampleTiles.RoadEnd, 2))));

    // Завершённая дорога и рядом отдельная незавершённая, пристроенная к полю.
    private static BoardFeatureGraph CompletedRoadWithSideRoad() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -2), SampleTiles.RoadEnd),
        (new(0, -1), SampleTiles.StraightRoad),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(0, 2), FeatureGraphTestBoard.Rotated(SampleTiles.RoadEnd, 2)),
        (new(1, -2), SampleTiles.StraightRoad),
        (new(1, -1), SampleTiles.StraightRoad)));

    private static FeatureSegmentRef Road(BoardPosition position, string featureId = "road") =>
        new(position, featureId);

    private static MeeplePlacement Meeple(Player player, FeatureSegmentRef segment) =>
        new(player.Id, segment);

    [Fact]
    public void ScoresACompletedRoadWithOneMeeple()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, 0)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(5, result.TileCount);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(5, scorer.Points);
        Assert.Equal(1, scorer.Meeples);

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

    [Fact]
    public void OnlyThePlayerWithTheMostMeeplesScores()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement[] placements =
        [
            Meeple(First, Road(new(0, -1))),
            Meeple(First, Road(new(0, 1))),
            Meeple(Second, Road(new(0, 0)))
        ];

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(5, scorer.Points);
        Assert.Equal(2, scorer.Meeples);

        // Возвращаются фигурки всех игроков, включая того, кто остался без очков.
        Assert.Equal(3, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void TiedPlayersBothScoreFullPoints()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement[] placements =
        [
            Meeple(First, Road(new(0, -1))),
            Meeple(Second, Road(new(0, 1)))
        ];

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        Assert.Equal(2, result.Scorers.Count);
        Assert.All(result.Scorers, scorer => Assert.Equal(5, scorer.Points));
        Assert.All(result.Scorers, scorer => Assert.Equal(1, scorer.Meeples));
        Assert.Equal(
            new[] { First.Id, Second.Id },
            result.Scorers.Select(scorer => scorer.PlayerId).OrderBy(id => id, StringComparer.Ordinal).ToArray());
        Assert.Equal(2, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void ThreeTiedPlayersAllScore()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement[] placements =
        [
            Meeple(First, Road(new(0, -1))),
            Meeple(Second, Road(new(0, 0))),
            Meeple(Third, Road(new(0, 1)))
        ];

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        Assert.Equal(3, result.Scorers.Count);
        Assert.All(result.Scorers, scorer => Assert.Equal(5, scorer.Points));
        Assert.Equal(3, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void ThePlayerWhoFinishedTheRoadIsNotNecessarilyTheScorer()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();

        // Плитку (0, 0), замкнувшую дорогу, выложил Second, но фигурку на дороге
        // ещё раньше поставил First. Second отметился фигуркой на поле.
        MeeplePlacement ownerMeeple = Meeple(First, Road(new(0, -1)));
        MeeplePlacement finisherMeeple = Meeple(Second, new FeatureSegmentRef(new(0, 0), "east-field"));
        MeeplePlacement[] placements = [ownerMeeple, finisherMeeple];

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.NotEqual(Second.Id, scorer.PlayerId);
        Assert.Equal(5, scorer.Points);

        // Фигурка на поле к этой дороге не относится и не возвращается.
        Assert.Equal(new[] { ownerMeeple }, result.MeeplesToReturn);
        Assert.DoesNotContain(finisherMeeple, result.MeeplesToReturn);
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

    [Fact]
    public void RoadEndedByACrossroadsIsCompleteAndScores()
    {
        BoardFeatureGraph graph = RoadEndedByCrossroads();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, -1)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0), "road-north"), [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(3, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { onRoad }, result.MeeplesToReturn);
    }

    [Fact]
    public void RoadEndedByACityIsCompleteAndScores()
    {
        BoardFeatureGraph graph = RoadEndedByCity();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, -1)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(3, Assert.Single(result.Scorers).Points);
    }

    [Fact]
    public void RoadEndedByAMonasteryIsCompleteAndScores()
    {
        BoardFeatureGraph graph = RoadEndedByMonastery();
        MeeplePlacement onRoad = Meeple(First, Road(new(0, 1)));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), [onRoad]);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(3, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { onRoad }, result.MeeplesToReturn);
    }

    [Fact]
    public void AFollowerPlacedOnTheCompletingTileScoresImmediately()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        FeatureSegmentRef completingSegment = Road(new(0, 0));

        // Дорога свободна: игрок выкладывает (0, 0), ставит фигурку и сразу получает очки.
        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), completingSegment).IsAllowed);

        MeeplePlacement follower = Meeple(First, completingSegment);
        RoadScoreResult result = RoadScoring.Score(graph, completingSegment, [follower]);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(5, scorer.Points);
        Assert.Equal(new[] { follower }, result.MeeplesToReturn);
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
    public void ScoringReturnsAllMeeplesOnTheRoadToTheirOwners()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();
        MeeplePlacement firstMeeple = Meeple(First, Road(new(0, -1)));
        MeeplePlacement secondMeeple = Meeple(Second, Road(new(0, 1)));
        MeeplePlacement[] placements = [firstMeeple, secondMeeple];

        Assert.Equal(First.MeepleSupply - 1, MeeplePlacementValidator.CountAvailableMeeples(placements, First));

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);
        MeeplePlacement[] remaining = placements.Except(result.MeeplesToReturn).ToArray();

        Assert.Equal(2, result.MeeplesToReturn.Count);
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, First));
        Assert.Equal(Second.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, Second));
    }

    [Fact]
    public void MeeplesOnAnotherRoadAreNeitherScoredNorReturned()
    {
        BoardFeatureGraph graph = CompletedRoadWithSideRoad();
        MeeplePlacement onCompletedRoad = Meeple(First, Road(new(0, -1)));
        MeeplePlacement onSideRoad = Meeple(Second, Road(new(1, -1)));
        MeeplePlacement[] placements = [onCompletedRoad, onSideRoad];

        RoadScoreResult result = RoadScoring.Score(graph, Road(new(0, 0)), placements);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(5, scorer.Points);
        Assert.Equal(new[] { onCompletedRoad }, result.MeeplesToReturn);
        Assert.DoesNotContain(onSideRoad, result.MeeplesToReturn);
    }

    [Fact]
    public void UnknownSegmentIsRejected()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();

        Assert.Throws<ArgumentException>(() =>
            RoadScoring.Score(graph, Road(new(9, 9)), []));
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = CompletedFiveTileRoad();

        Assert.Throws<ArgumentNullException>(() =>
            RoadScoring.Score(null!, Road(new(0, 0)), []));
        Assert.Throws<ArgumentNullException>(() =>
            RoadScoring.Score(graph, Road(new(0, 0)), null!));
    }
}