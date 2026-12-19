using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Xunit;

namespace Carcassonne.Tests.Scoring;

public class CityScoringTests
{
    [Fact]
    public void AddingATileMergesCitiesAndTheirOwnersShareThePoints()
    {
        var board = Graph((new(0, -1), SampleTiles.CityEnd.Rotate(180)), (new(0, 1), SampleTiles.CityEnd));
        MeeplePlacement[] meeples = [Meeple(First, City(new(0, -1))), Meeple(Second, City(new(0, 1)))];

        Assert.Equal(2, board.GetGroups(TileFeatureType.City).Count);
        Assert.False(new FeatureScoring(board, meeples).Score(City(new(0, -1))).IsCompleted);

        board.AddTile(new(0, 0), SampleTiles.CityAcross);
        var score = new FeatureScoring(board, meeples).Score(City(new(0, 0)));
        Assert.Single(board.GetGroups(TileFeatureType.City));
        Assert.True(score.IsCompleted);
        Assert.Equal(3, score.Feature.TileCount);
        Assert.Equal(2, score.Scorers.Count);
        Assert.All(score.Scorers, player => Assert.Equal(6, player.Points));
        Assert.Equal(meeples, score.MeeplesToReturn);
    }

    [Fact]
    public void TwoIndependentCitiesOnOneTileAreScoredSeparately()
    {
        var board = Graph((new(0, 0), SampleTiles.SplitCities));
        Assert.Equal(2, board.GetGroups(TileFeatureType.City).Count);
        board.AddTile(new(0, -1), SampleTiles.CityEnd.Rotate(180));
        board.AddTile(new(0, 1), SampleTiles.CityEnd);
        var north = Meeple(First, City(new(0, -1)));
        var south = Meeple(Second, City(new(0, 1)));

        foreach (var (id, meeple) in new[] { ("north-city", north), ("south-city", south) })
        {
            var score = new FeatureScoring(board, [north, south]).Score(City(new(0, 0), id));
            Assert.True(score.IsCompleted);
            Assert.Equal(2, score.Feature.TileCount);
            Assert.Equal(new PlayerScore(meeple.PlayerId, 4, 1), Assert.Single(score.Scorers));
            Assert.Equal(meeple, Assert.Single(score.MeeplesToReturn));
        }
    }

    [Theory]
    [InlineData(true, 2, 10)]
    [InlineData(false, 1, 8)]
    public void CityWithPennantsScoresTwoExtraPointsForEachPennant(bool secondPennant, int pennants, int points)
    {
        var board = Graph((new(0, -1), SampleTiles.CityEndWithPennant.Rotate(180)),
            (new(0, 0), SampleTiles.CityAcross),
            (new(0, 1), secondPennant ? SampleTiles.CityEndWithPennant : SampleTiles.CityEnd));
        var segment = City(new(0, 0));
        var score = new FeatureScoring(board, [Meeple(First, segment)]).Score(segment);
        Assert.True(score.IsCompleted);
        Assert.Equal(3, score.Feature.TileCount);
        Assert.Equal(pennants, Assert.IsType<CityGroup>(score.Feature).PennantCount);
        Assert.Equal(points, Assert.Single(score.Scorers).Points);
        Assert.Equal(points / 2, new FeatureScoring(board, [Meeple(First, segment)]).Score(segment, final: true).Points);
    }
}
