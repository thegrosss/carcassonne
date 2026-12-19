using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using Xunit;

namespace Carcassonne.Tests.Scoring;

public class FieldScoringTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void OnlyCompletedCitiesOnTheFieldCount(int completedCities)
    {
        var board = FeatureGraphTestBoard.Create((new(0, 0), SampleTiles.SplitCities.Rotate(90)));
        if (completedCities >= 1)
            board[new(1, 0)] = SampleTiles.CityEndWithPennant.Rotate(270);
        if (completedCities == 2)
            board[new(-1, 0)] = SampleTiles.CityEnd.Rotate(90);

        var farmer = new MeeplePlacement("red", new(new(0, 0), "field"));
        var scores = new FeatureScoring(new GameBoard(board), [farmer]).FinalScores();
        var result = AssertScore<FieldGroup>(Assert.Single(scores));

        Assert.Equal(completedCities, result.Points / 3);
        Assert.Equal(3 * completedCities, Assert.Single(result.Scorers).Points);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MergedFieldCountsTheSameCityOnceAndPaysTheMajority(bool extraRedFarmer)
    {
        // Поле огибает закрытый город через две плитки слева и касается обеих его половин.
        var graph = new GameBoard(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.CityEnd.Rotate(180)),
            (new(0, 1), SampleTiles.CityEnd),
            (new(-1, 0), SampleTiles.Monastery),
            (new(-1, 1), SampleTiles.Monastery)));
        var farmers = new List<MeeplePlacement>
        {
            new("red", new(new(0, 0), "field")),
            new("blue", new(new(0, 1), "field"))
        };
        if (extraRedFarmer)
            farmers.Add(new("red", new(new(-1, 0), "field")));

        var result = AssertScore<FieldGroup>(Assert.Single(new FeatureScoring(graph, farmers).FinalScores()));

        Assert.Equal(1, result.Points / 3);
        string[] leaders = extraRedFarmer ? ["red"] : ["blue", "red"];
        Assert.Equal(leaders, result.Scorers.Select(score => score.PlayerId));
        Assert.All(result.Scorers, score => Assert.Equal(3, score.Points));
    }

    [Fact]
    public void SeparateFieldsCanBothScoreTheSameCity()
    {
        var graph = new GameBoard(FeatureGraphTestBoard.Create(
            (new(0, -1), SampleTiles.CityEnd.Rotate(180)),
            (new(0, 0), SampleTiles.CityAcross),
            (new(0, 1), SampleTiles.CityEnd)));
        MeeplePlacement[] farmers =
        [
            new("red", new(new(0, 0), "west-field")),
            new("blue", new(new(0, 0), "east-field"))
        ];

        var results = new FeatureScoring(graph, farmers).FinalScores();

        Assert.Equal(2, results.Count);
        Assert.All(results, field => Assert.Equal(3, Assert.Single(field.Scorers).Points));
    }
}
