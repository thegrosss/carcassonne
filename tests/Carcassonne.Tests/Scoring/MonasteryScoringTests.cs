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

// Задача 5: подсчёт очков за монастырь.
public class MonasteryScoringTests
{
    private static readonly BoardPosition MonasteryPosition = new(0, 0);

    private static readonly BoardPosition[] OrthogonalPositions =
        [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    private static readonly BoardPosition[] DiagonalPositions =
        [new(1, -1), new(1, 1), new(-1, 1), new(-1, -1)];

    private static readonly BoardPosition[] AllSurroundingPositions = [.. OrthogonalPositions, .. DiagonalPositions];

    // Монастырь в клетке (0, 0) и занятые клетки вокруг него.
    private static GameBoard MonasteryWithSurroundings(params BoardPosition[] surrounding)
    {
        var board = surrounding.ToDictionary(position => position, _ => SampleTiles.Monastery);
        board.Add(MonasteryPosition, SampleTiles.Monastery);
        return new GameBoard(board);
    }

    private static readonly FeatureSegmentRef Segment = new(MonasteryPosition, "monastery");

    public static TheoryData<BoardPosition[]> PartialRings => new() { Array.Empty<BoardPosition>(), OrthogonalPositions, DiagonalPositions };

    [Theory]
    [MemberData(nameof(PartialRings))]
    public void PartialRingDoesNotScoreDuringPlay(BoardPosition[] neighbours)
    {
        var graph = MonasteryWithSurroundings(neighbours);
        var result = new FeatureScoring(graph, [Meeple(First, Segment)]).Score(Segment);

        Assert.False(result.IsCompleted);
        Assert.Equal(neighbours.Length, ((MonasteryGroup)result.Feature).SurroundingTileCount);
        Assert.Equal(1 + neighbours.Length, result.Points);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void LastTilePlacedDiagonallyCompletesTheMonastery()
    {
        var missingDiagonal = new BoardPosition(1, 1);
        BoardPosition[] withoutLastTile = AllSurroundingPositions
            .Where(position => position != missingDiagonal)
            .ToArray();

        MeeplePlacement meeple = Meeple(First, Segment);

        // До хода: заняты семь клеток из восьми, монастырь не завершён.
        FeatureScoreResult before = new FeatureScoring(MonasteryWithSurroundings(withoutLastTile), [meeple]).Score(Segment);

        Assert.False(before.IsCompleted);
        Assert.Equal(7, ((MonasteryGroup)before.Feature).SurroundingTileCount);
        Assert.Equal(8, before.Points);
        Assert.Empty(before.Scorers);

        // Последняя нужная плитка встала по диагонали — монастырь завершён.
        FeatureScoreResult after = new FeatureScoring(MonasteryWithSurroundings(AllSurroundingPositions), [meeple]).Score(Segment);

        Assert.True(after.IsCompleted);
        Assert.Equal(8, ((MonasteryGroup)after.Feature).SurroundingTileCount);
        Assert.Equal(9, after.Points);
        Assert.Equal(new PlayerScore(First.Id, 9, 1), Assert.Single(after.Scorers));
        MeeplePlacement[] placements = [meeple];
        var remaining = placements.Except(after.MeeplesToReturn).ToArray();
        Assert.Equal(First.MeepleSupply - 1, First.AvailableMeeples(placements));
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, First.AvailableMeeples(remaining));
        Assert.Equal(new[] { meeple }, after.MeeplesToReturn);
    }

    [Fact]
    public void CompletedMonasteryWithoutMeeplesAwardsNoPoints()
    {
        GameBoard graph = MonasteryWithSurroundings(AllSurroundingPositions);

        FeatureScoreResult result = new FeatureScoring(graph, []).Score(Segment);

        Assert.True(result.IsCompleted);
        Assert.Equal(9, result.Points);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void MeeplesOnNeighbouringTilesAreNotReturned()
    {
        GameBoard graph = MonasteryWithSurroundings(AllSurroundingPositions);
        MeeplePlacement monasteryMeeple = Meeple(First, Segment);
        MeeplePlacement neighbourMeeple = Meeple(Second, new FeatureSegmentRef(new(1, 0), "field"));

        FeatureScoreResult result = new FeatureScoring(graph, [monasteryMeeple, neighbourMeeple]).Score(Segment);

        Assert.Equal(First.Id, Assert.Single(result.Scorers).PlayerId);
        Assert.Equal(new[] { monasteryMeeple }, result.MeeplesToReturn);
        Assert.DoesNotContain(neighbourMeeple, result.MeeplesToReturn);
    }

    [Theory]
    [InlineData(false, 4)]
    [InlineData(true, 9)]
    public void FinalScoringCountsTheMonasteryAndItsNeighbours(bool surrounded, int points)
    {
        BoardPosition[] neighbours = surrounded ? AllSurroundingPositions : [new(0, -1), new(1, 0), new(1, 1)];
        var graph = MonasteryWithSurroundings(neighbours);
        var result = new FeatureScoring(graph, [Meeple(First, Segment)]).Score(Segment, final: true);

        Assert.Equal(surrounded, result.IsCompleted);
        Assert.Equal(neighbours.Length, ((MonasteryGroup)result.Feature).SurroundingTileCount);
        Assert.Equal(points, result.Points);
        Assert.Equal(new PlayerScore(First.Id, points, 1), Assert.Single(result.Scorers));
        Assert.Empty(result.MeeplesToReturn);
    }
}
