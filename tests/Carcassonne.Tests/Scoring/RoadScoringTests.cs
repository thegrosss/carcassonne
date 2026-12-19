using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Xunit;

namespace Carcassonne.Tests.Scoring;

public class RoadScoringTests
{
    private static GameBoard RoadBoard(bool completed = true)
    {
        var board = Graph((new(0, -2), SampleTiles.RoadEnd), (new(0, -1), SampleTiles.StraightRoad),
            (new(0, 0), SampleTiles.StraightRoad), (new(0, 1), SampleTiles.StraightRoad));
        if (completed)
            board.AddTile(new(0, 2), SampleTiles.RoadEnd.Rotate(180));
        return board;
    }

    [Theory]
    [InlineData(true, true, 5)]
    [InlineData(true, false, 0)]
    [InlineData(false, true, 0)]
    public void ScoresOnlyACompletedRoadWithMeeples(bool complete, bool occupied, int points)
    {
        var board = RoadBoard(complete);
        var segment = Road(new(0, 0));
        Assert.True(board.ValidateMeeple(First, [], segment.Position, segment).IsAllowed);
        MeeplePlacement[] meeples = occupied ? [Meeple(First, segment)] : [];

        var score = new FeatureScoring(board, meeples).Score(segment);
        Assert.Equal(complete, score.IsCompleted);
        Assert.Equal(complete ? 5 : 4, score.Feature.TileCount);
        Assert.Equal(points, score.Scorers.Sum(player => player.Points));
        Assert.Equal(complete ? meeples : [], score.MeeplesToReturn);
    }

    [Theory]
    [InlineData("first", "first", "second", "first", 2)]
    [InlineData("first", "second", null, "first,second", 1)]
    [InlineData("first", "second", "third", "first,second,third", 1)]
    public void MajorityAndTiesAwardFullPoints(string a, string b, string? c, string winners, int majority)
    {
        var meeples = new List<MeeplePlacement> { new(a, Road(new(0, -1))), new(b, Road(new(0, 1))) };
        if (c is not null)
            meeples.Add(new(c, Road(new(0, 0))));

        var score = new FeatureScoring(RoadBoard(), meeples).Score(Road(new(0, 0)));
        Assert.Equal(winners.Split(',').Select(id => new PlayerScore(id, 5, majority)), score.Scorers);
        Assert.Equal(meeples, score.MeeplesToReturn);
    }

    [Theory]
    [InlineData(0, 0, "east-field")]
    [InlineData(1, -1, "road")]
    public void OnlyTheOccupiedRoadScoresAndReturnsItsMeeple(int x, int y, string otherFeature)
    {
        var board = RoadBoard();
        board.AddTile(new(1, -1), SampleTiles.StraightRoad);
        var owner = Meeple(First, Road(new(0, -1)));
        var other = Meeple(Second, new FeatureSegmentRef(new(x, y), otherFeature));
        var score = new FeatureScoring(board, [owner, other]).Score(Road(new(0, 0)));

        Assert.Equal(new PlayerScore(First.Id, 5, 1), Assert.Single(score.Scorers));
        Assert.Equal(owner, Assert.Single(score.MeeplesToReturn));
    }

    [Fact]
    public void LoopRoadScoresOnePointPerTile()
    {
        var board = Graph((new(0, 0), SampleTiles.CurvedRoad.Rotate(180)),
            (new(1, 0), SampleTiles.CurvedRoad.Rotate(270)), (new(1, 1), SampleTiles.CurvedRoad),
            (new(0, 1), SampleTiles.CurvedRoad.Rotate(90)));
        var segment = Road(new(0, 0));
        var score = new FeatureScoring(board, [Meeple(First, segment)]).Score(segment);
        Assert.True(score.IsCompleted);
        Assert.Equal(4, score.Feature.TileCount);
        Assert.Equal(4, Assert.Single(score.Scorers).Points);
    }

    public static TheoryData<TileDefinition, string> RoadEnds => new()
    {
        { SampleTiles.Crossroads, "road-north" },
        { SampleTiles.RoadEndAtCity, "road" },
        { SampleTiles.MonasteryWithRoad.Rotate(180), "road" }
    };

    [Theory]
    [MemberData(nameof(RoadEnds))]
    public void RoadScoresWhenItReachesAnEnd(TileDefinition end, string featureId)
    {
        var board = Graph((new(0, -2), SampleTiles.RoadEnd), (new(0, -1), SampleTiles.StraightRoad), (new(0, 0), end));
        var robber = Meeple(First, Road(new(0, -1)));
        var score = new FeatureScoring(board, [robber]).Score(Road(new(0, 0), featureId));
        Assert.True(score.IsCompleted);
        Assert.Equal(3, Assert.Single(score.Scorers).Points);
        Assert.Equal(robber, Assert.Single(score.MeeplesToReturn));
    }
}
