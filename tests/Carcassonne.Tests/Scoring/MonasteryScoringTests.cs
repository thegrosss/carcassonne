using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using Xunit;

namespace Carcassonne.Tests.Scoring;

// Задача 5: подсчёт очков за монастырь.
public class MonasteryScoringTests
{
    private static readonly Player First = new("first");
    private static readonly Player Second = new("second");

    private static readonly BoardPosition MonasteryPosition = new(0, 0);

    private static readonly BoardPosition[] OrthogonalPositions =
        [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    private static readonly BoardPosition[] DiagonalPositions =
        [new(1, -1), new(1, 1), new(-1, 1), new(-1, -1)];

    private static readonly BoardPosition[] AllSurroundingPositions =
    [
        new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1)
    ];

    // Монастырь в клетке (0, 0) и занятые клетки вокруг него.
    private static BoardFeatureGraph MonasteryWithSurroundings(params BoardPosition[] surrounding)
    {
        var tiles = new List<(BoardPosition Position, TileDefinition Tile)>
        {
            (MonasteryPosition, SampleTiles.Monastery)
        };

        foreach (BoardPosition position in surrounding)
            tiles.Add((position, SampleTiles.Monastery));

        return BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(tiles.ToArray()));
    }

    private static FeatureSegmentRef Monastery(BoardPosition position) => new(position, "monastery");

    private static MeeplePlacement Meeple(Player player, FeatureSegmentRef segment) =>
        new(player.Id, segment);

    [Fact]
    public void MonasteryWithoutSurroundingTilesIsNotCompleted()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings();
        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement meeple = Meeple(First, segment);

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, [meeple]);

        Assert.False(result.IsCompleted);
        Assert.Equal(0, result.SurroundingTileCount);
        // Пока это только очки конца партии: 1 за плитку монастыря.
        Assert.Equal(1, result.Points);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void OrthogonalNeighboursAloneDoNotCompleteTheMonastery()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(OrthogonalPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, [Meeple(First, segment)]);

        // Четыре клетки по сторонам — это ещё не полное окружение.
        Assert.False(result.IsCompleted);
        Assert.Equal(4, result.SurroundingTileCount);
        Assert.Equal(5, result.Points);
        Assert.Empty(result.Scorers);
    }

    [Fact]
    public void DiagonalNeighboursCountTowardsCompletion()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(DiagonalPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, [Meeple(First, segment)]);

        // Диагональные клетки тоже соседние, но одних диагоналей недостаточно.
        Assert.False(result.IsCompleted);
        Assert.Equal(4, result.SurroundingTileCount);
        Assert.Equal(5, result.Points);
    }

    [Fact]
    public void MonasterySurroundedByEightTilesScoresNinePoints()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(AllSurroundingPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement meeple = Meeple(First, segment);

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, [meeple]);

        Assert.True(result.IsCompleted);
        Assert.Equal(8, result.SurroundingTileCount);
        Assert.Equal(9, result.Points);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(9, scorer.Points);
        Assert.Equal(1, scorer.Meeples);

        Assert.Equal(new[] { meeple }, result.MeeplesToReturn);
    }

    [Fact]
    public void LastTilePlacedDiagonallyCompletesTheMonastery()
    {
        var missingDiagonal = new BoardPosition(1, 1);
        BoardPosition[] withoutLastTile = AllSurroundingPositions
            .Where(position => position != missingDiagonal)
            .ToArray();

        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement meeple = Meeple(First, segment);

        // До хода: заняты семь клеток из восьми, монастырь не завершён.
        MonasteryScoreResult before = MonasteryScoring.Score(
            MonasteryWithSurroundings(withoutLastTile), segment, [meeple]);

        Assert.False(before.IsCompleted);
        Assert.Equal(7, before.SurroundingTileCount);
        Assert.Equal(8, before.Points);
        Assert.Empty(before.Scorers);

        // Последняя нужная плитка встала по диагонали — монастырь завершён.
        MonasteryScoreResult after = MonasteryScoring.Score(
            MonasteryWithSurroundings(AllSurroundingPositions), segment, [meeple]);

        Assert.True(after.IsCompleted);
        Assert.Equal(8, after.SurroundingTileCount);
        Assert.Equal(9, after.Points);
        Assert.Equal(9, Assert.Single(after.Scorers).Points);
        Assert.Equal(new[] { meeple }, after.MeeplesToReturn);
    }

    [Fact]
    public void CompletedMonasteryWithoutMeeplesAwardsNoPoints()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(AllSurroundingPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, []);

        Assert.True(result.IsCompleted);
        Assert.Equal(9, result.Points);
        Assert.Empty(result.Scorers);
        Assert.False(result.HasScorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void ScoringReturnsTheMeepleToItsOwner()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(AllSurroundingPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement meeple = Meeple(First, segment);
        MeeplePlacement[] placements = [meeple];

        Assert.Equal(First.MeepleSupply - 1, MeeplePlacementValidator.CountAvailableMeeples(placements, First));

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, placements);
        MeeplePlacement[] remaining = placements.Except(result.MeeplesToReturn).ToArray();

        Assert.Single(result.MeeplesToReturn);
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, First));
    }

    [Fact]
    public void MeeplesOnNeighbouringTilesAreNotReturned()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(AllSurroundingPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement monasteryMeeple = Meeple(First, segment);
        MeeplePlacement neighbourMeeple = Meeple(Second, new FeatureSegmentRef(new(1, 0), "field"));

        MonasteryScoreResult result = MonasteryScoring.Score(graph, segment, [monasteryMeeple, neighbourMeeple]);

        Assert.Equal(First.Id, Assert.Single(result.Scorers).PlayerId);
        Assert.Equal(new[] { monasteryMeeple }, result.MeeplesToReturn);
        Assert.DoesNotContain(neighbourMeeple, result.MeeplesToReturn);
    }

    [Fact]
    public void IncompleteMonasteryScoresPartiallyAtEndOfGame()
    {
        BoardPosition[] threeTiles = [new(0, -1), new(1, 0), new(1, 1)];
        BoardFeatureGraph graph = MonasteryWithSurroundings(threeTiles);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);
        MeeplePlacement meeple = Meeple(First, segment);

        MonasteryScoreResult result = MonasteryScoring.ScoreAtEndOfGame(graph, segment, [meeple]);

        Assert.False(result.IsCompleted);
        Assert.Equal(3, result.SurroundingTileCount);
        // 1 за плитку монастыря и по 1 за каждую занятую клетку вокруг.
        Assert.Equal(4, result.Points);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(4, scorer.Points);
        // Партия окончена, фигурки не возвращаются.
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void CompletedMonasteryAtEndOfGameScoresNinePointsWithoutReturns()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(AllSurroundingPositions);
        FeatureSegmentRef segment = Monastery(MonasteryPosition);

        MonasteryScoreResult result = MonasteryScoring.ScoreAtEndOfGame(
            graph, segment, [Meeple(First, segment)]);

        Assert.True(result.IsCompleted);
        Assert.Equal(9, result.Points);
        Assert.Equal(9, Assert.Single(result.Scorers).Points);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void CountSurroundingTilesIncludesDiagonals()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings(new(1, -1), new(-1, 1));

        Assert.Equal(2, MonasteryScoring.CountSurroundingTiles(graph, MonasteryPosition));
        Assert.Equal(0, MonasteryScoring.CountSurroundingTiles(graph, new(5, 5)));
    }

    [Fact]
    public void UnknownSegmentIsRejected()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings();

        Assert.Throws<ArgumentException>(() =>
            MonasteryScoring.Score(graph, new FeatureSegmentRef(new(9, 9), "monastery"), []));
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = MonasteryWithSurroundings();

        Assert.Throws<ArgumentNullException>(() =>
            MonasteryScoring.Score(null!, Monastery(MonasteryPosition), []));
        Assert.Throws<ArgumentNullException>(() =>
            MonasteryScoring.Score(graph, Monastery(MonasteryPosition), null!));
        Assert.Throws<ArgumentNullException>(() =>
            MonasteryScoring.ScoreAtEndOfGame(null!, Monastery(MonasteryPosition), []));
    }
}