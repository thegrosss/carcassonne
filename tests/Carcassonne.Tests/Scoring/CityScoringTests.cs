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

// Задача 4: связность и очки городов.
public class CityScoringTests
{
    // Две независимые части города на одной плите, каждая закрыта своей плиткой.
    private static BoardFeatureGraph TwoSeparateCitiesOnOneTile() => Graph(
        (new(0, -1), Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 0), SampleTiles.SplitCities),
        (new(0, 1), SampleTiles.CityEnd));

    // Завершённый город из двух плиток: два «городских конца» поставлены навстречу.
    private static BoardFeatureGraph TwoTileCity() => Graph(
        (new(0, 0), Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 1), SampleTiles.CityEnd));

    // Город из трёх плиток: две плитки соединены проходящей плиткой.
    private static BoardFeatureGraph ThreeTileCity() => Graph(
        (new(0, -1), Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 0), SampleTiles.CityAcross),
        (new(0, 1), SampleTiles.CityEnd));

    [Fact]
    public void TwoCitySegmentsOnOneTileRemainSeparateObjects()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.SplitCities));

        Assert.Equal(2, graph.GetGroups(TileFeatureType.City).Count);

        FeatureGroup north = graph.GetGroup(City(new(0, 0), "north-city"));
        FeatureGroup south = graph.GetGroup(City(new(0, 0), "south-city"));

        Assert.NotSame(north, south);
        Assert.Equal(1, north.SegmentCount);
        Assert.Equal(1, south.SegmentCount);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "south-city"), north.Segments);
    }

    [Fact]
    public void CityPartsConnectAcrossNeighbouringTiles()
    {
        BoardFeatureGraph graph = TwoTileCity();
        FeatureSegmentRef segment = City(new(0, 1));
        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], segment.Position, segment).IsAllowed);
        MeeplePlacement onCity = Meeple(First, segment);

        CityScoreResult result = CityScoring.Score(graph, segment, [onCity]);

        Assert.True(result.IsCompleted);
        Assert.Equal(2, result.Feature.SegmentCount);
        Assert.Equal(2, result.TileCount);
        Assert.Equal(4, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { onCity }, result.MeeplesToReturn);
    }

    [Fact]
    public void MergingPreviouslyIndependentCitiesJoinsThemIntoOneObject()
    {
        // До хода: два отдельных города в (0, -1) и (0, 1), средняя клетка пуста.
        BoardFeatureGraph beforeMerge = Graph(
            (new(0, -1), Rotated(SampleTiles.CityEnd, 2)),
            (new(0, 1), SampleTiles.CityEnd));

        Assert.Equal(2, beforeMerge.GetGroups(TileFeatureType.City).Count);
        Assert.False(CityScoring.Score(beforeMerge, City(new(0, -1)), []).IsCompleted);

        // Плитка (0, 0) с проходящим городом соединяет их в один город из трёх плиток.
        BoardFeatureGraph afterMerge = ThreeTileCity();
        Assert.Single(afterMerge.GetGroups(TileFeatureType.City));

        MeeplePlacement[] placements =
        [
            Meeple(First, City(new(0, -1))),
            Meeple(Second, City(new(0, 1)))
        ];

        CityScoreResult result = CityScoring.Score(afterMerge, City(new(0, 0)), placements);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        // Равное большинство: очки получают оба игрока в полном размере.
        Assert.Equal(2, result.Scorers.Count);
        Assert.All(result.Scorers, scorer => Assert.Equal(6, scorer.Points));
        Assert.Equal(placements, result.MeeplesToReturn);
        Assert.Equal(First.MeepleSupply - 1, MeeplePlacementValidator.CountAvailableMeeples(placements, First));
        var remaining = placements.Except(result.MeeplesToReturn).ToArray();
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, First));
        Assert.Equal(Second.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, Second));
    }

    [Fact]
    public void UnfinishedCityIsNotScored()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.CityAcross));
        MeeplePlacement onCity = Meeple(First, City(new(0, 0)));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), [onCity]);

        Assert.Equal(1, result.Feature.SegmentCount);
        Assert.Equal(1, result.TileCount);
        Assert.False(result.IsCompleted);
        Assert.Empty(result.Scorers);
        Assert.Empty(result.MeeplesToReturn);
        Assert.Equal(2, result.Feature.OpenExits.Count);
    }

    [Fact]
    public void CompletedCityWithoutMeeplesAwardsNoPoints()
    {
        BoardFeatureGraph graph = TwoTileCity();

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), []);

        Assert.True(result.IsCompleted);
        Assert.Equal(2, result.TileCount);
        Assert.Empty(result.Scorers);
        Assert.False(result.HasScorers);
        Assert.Empty(result.MeeplesToReturn);
    }

    [Fact]
    public void TwoIndependentCitiesOnOneTileAreScoredSeparately()
    {
        BoardFeatureGraph graph = TwoSeparateCitiesOnOneTile();
        Assert.Equal(2, graph.GetGroups(TileFeatureType.City).Count);

        MeeplePlacement onNorthCity = Meeple(First, City(new(0, -1)));
        MeeplePlacement onSouthCity = Meeple(Second, City(new(0, 1)));
        MeeplePlacement[] placements = [onNorthCity, onSouthCity];

        foreach (var (id, meeple) in new[] { ("north-city", onNorthCity), ("south-city", onSouthCity) })
        {
            var result = CityScoring.Score(graph, City(new(0, 0), id), placements);
            Assert.True(result.IsCompleted);
            Assert.Equal(2, result.TileCount);
            Assert.Equal(new PlayerScore(meeple.PlayerId, 4, 1), Assert.Single(result.Scorers));
            Assert.Equal(meeple, Assert.Single(result.MeeplesToReturn));
        }
    }

    [Theory]
    [InlineData("first", "first", "second", "first", 2)]
    [InlineData("first", "second", null, "first,second", 1)]
    [InlineData("first", "second", "third", "first,second,third", 1)]
    public void MajorityAndTiesAwardFullPoints(string a, string b, string? c, string winners, int majority)
    {
        var placements = new List<MeeplePlacement> { new(a, City(new(0, -1))), new(b, City(new(0, 1))) };
        if (c is not null)
            placements.Add(new(c, City(new(0, 0))));

        var result = CityScoring.Score(ThreeTileCity(), City(new(0, 0)), placements);
        var expected = winners.Split(',').Select(id => new PlayerScore(id, 6, majority));
        Assert.Equal(expected, result.Scorers);
        Assert.Equal(placements, result.MeeplesToReturn);
    }

    [Theory]
    [InlineData(true, 2, 10)]
    [InlineData(false, 1, 8)]
    public void CityWithPennantsScoresTwoExtraPointsForEachPennant(bool secondPennant, int pennants, int points)
    {
        BoardFeatureGraph graph = Graph(
            (new(0, -1), Rotated(SampleTiles.CityEndWithPennant, 2)),
            (new(0, 0), SampleTiles.CityAcross),
            (new(0, 1), secondPennant ? SampleTiles.CityEndWithPennant : SampleTiles.CityEnd));
        MeeplePlacement onCity = Meeple(First, City(new(0, 0)));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), [onCity]);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(pennants, result.PennantCount);
        // 3 плитки × 2 + 2 герба × 2 = 10 очков.
        Assert.Equal(points, Assert.Single(result.Scorers).Points);
    }

    [Fact]
    public void UnknownSegmentAndNullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = TwoTileCity();

        Assert.Throws<ArgumentException>(() => CityScoring.Score(graph, City(new(9, 9)), []));
        Assert.Throws<ArgumentNullException>(() => CityScoring.Score(null!, City(new(0, 0)), []));
        Assert.Throws<ArgumentNullException>(() =>
            CityScoring.Score(graph, City(new(0, 0)), null!));
    }
}
