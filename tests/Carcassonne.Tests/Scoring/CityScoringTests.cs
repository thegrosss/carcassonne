using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using Xunit;

namespace Carcassonne.Tests.Scoring;

// Задача 4: связность и очки городов.
public class CityScoringTests
{
    private static readonly Player First = new("first");
    private static readonly Player Second = new("second");
    private static readonly Player Third = new("third");

    // Две независимые части города на одной плите, каждая закрыта своей плиткой.
    private static BoardFeatureGraph TwoSeparateCitiesOnOneTile() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -1), FeatureGraphTestBoard.Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 0), SampleTiles.SplitCities),
        (new(0, 1), SampleTiles.CityEnd)));

    // Завершённый город из двух плиток: два «городских конца» поставлены навстречу.
    private static BoardFeatureGraph TwoTileCity() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, 0), FeatureGraphTestBoard.Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 1), SampleTiles.CityEnd)));

    // Город из трёх плиток: две плитки соединены проходящей плиткой.
    private static BoardFeatureGraph ThreeTileCity() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -1), FeatureGraphTestBoard.Rotated(SampleTiles.CityEnd, 2)),
        (new(0, 0), SampleTiles.CityAcross),
        (new(0, 1), SampleTiles.CityEnd)));

    private static FeatureSegmentRef City(BoardPosition position, string featureId = "city") =>
        new(position, featureId);

    private static MeeplePlacement Meeple(Player player, FeatureSegmentRef segment) =>
        new(player.Id, segment);

    [Fact]
    public void TwoCitySegmentsOnOneTileRemainSeparateObjects()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.SplitCities)));

        Assert.Equal(2, graph.GetGroups(TileFeatureType.City).Count);

        FeatureGroup north = graph.GetGroup(City(new(0, 0), "north-city"));
        FeatureGroup south = graph.GetGroup(City(new(0, 0), "south-city"));

        Assert.NotSame(north, south);
        Assert.Equal(1, north.SegmentCount);
        Assert.Equal(1, south.SegmentCount);
        Assert.DoesNotContain(new FeatureSegmentRef(new(0, 0), "south-city"), north.Segments);
    }

    [Fact]
    public void CityThroughOneTileIsASingleObject()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.CityAcross)));

        FeatureGroup city = graph.GetGroup(City(new(0, 0)));

        // Один участок, но два выхода: город проходит через плитку и пока открыт с обеих сторон.
        Assert.Equal(1, city.SegmentCount);
        Assert.Equal(1, city.TileCount);
        Assert.Equal(2, city.OpenExits.Count);
    }

    [Fact]
    public void CityPartsConnectAcrossNeighbouringTiles()
    {
        BoardFeatureGraph graph = TwoTileCity();
        FeatureSegmentRef segment = City(new(0, 1));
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
        BoardFeatureGraph beforeMerge = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, -1), FeatureGraphTestBoard.Rotated(SampleTiles.CityEnd, 2)),
            (new(0, 1), SampleTiles.CityEnd)));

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
        Assert.Equal(2, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void UnfinishedCityIsNotScored()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.CityAcross)));
        MeeplePlacement onCity = Meeple(First, City(new(0, 0)));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), [onCity]);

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

        CityScoreResult north = CityScoring.Score(graph, City(new(0, 0), "north-city"), placements);
        CityScoreResult south = CityScoring.Score(graph, City(new(0, 0), "south-city"), placements);

        Assert.True(north.IsCompleted);
        Assert.Equal(2, north.TileCount);
        Assert.Equal(First.Id, Assert.Single(north.Scorers).PlayerId);
        Assert.Equal(4, Assert.Single(north.Scorers).Points);
        Assert.Equal(new[] { onNorthCity }, north.MeeplesToReturn);

        Assert.True(south.IsCompleted);
        Assert.Equal(2, south.TileCount);
        Assert.Equal(Second.Id, Assert.Single(south.Scorers).PlayerId);
        Assert.Equal(4, Assert.Single(south.Scorers).Points);
        Assert.Equal(new[] { onSouthCity }, south.MeeplesToReturn);
    }

    [Fact]
    public void OnlyThePlayerWithTheMostMeeplesScores()
    {
        BoardFeatureGraph graph = ThreeTileCity();
        MeeplePlacement[] placements =
        [
            Meeple(First, City(new(0, -1))),
            Meeple(First, City(new(0, 1))),
            Meeple(Second, City(new(0, 0)))
        ];

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), placements);

        PlayerScore scorer = Assert.Single(result.Scorers);
        Assert.Equal(First.Id, scorer.PlayerId);
        Assert.Equal(6, scorer.Points);
        Assert.Equal(2, scorer.Meeples);

        // Возвращаются фигурки всех игроков, включая оставшегося без очков.
        Assert.Equal(3, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void TiedPlayersBothScoreFullPoints()
    {
        BoardFeatureGraph graph = ThreeTileCity();
        MeeplePlacement[] placements =
        [
            Meeple(First, City(new(0, -1))),
            Meeple(Second, City(new(0, 1)))
        ];

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), placements);

        Assert.Equal(2, result.Scorers.Count);
        Assert.All(result.Scorers, scorer => Assert.Equal(6, scorer.Points));
        Assert.All(result.Scorers, scorer => Assert.Equal(1, scorer.Meeples));
        Assert.Equal(2, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void ThreeTiedPlayersAllScore()
    {
        BoardFeatureGraph graph = ThreeTileCity();
        MeeplePlacement[] placements =
        [
            Meeple(First, City(new(0, -1))),
            Meeple(Second, City(new(0, 0))),
            Meeple(Third, City(new(0, 1)))
        ];

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), placements);

        Assert.Equal(3, result.Scorers.Count);
        Assert.All(result.Scorers, scorer => Assert.Equal(6, scorer.Points));
        Assert.Equal(3, result.MeeplesToReturn.Count);
    }

    [Fact]
    public void CityWithPennantsScoresTwoExtraPointsForEachPennant()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, -1), FeatureGraphTestBoard.Rotated(SampleTiles.CityEndWithPennant, 2)),
            (new(0, 0), SampleTiles.CityAcross),
            (new(0, 1), SampleTiles.CityEndWithPennant)));
        MeeplePlacement onCity = Meeple(First, City(new(0, 0)));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), [onCity]);

        Assert.True(result.IsCompleted);
        Assert.Equal(3, result.TileCount);
        Assert.Equal(2, result.PennantCount);
        // 3 плитки × 2 + 2 герба × 2 = 10 очков.
        Assert.Equal(10, Assert.Single(result.Scorers).Points);
    }

    [Fact]
    public void CityWithOnePennantGetsOnlyOneBonus()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, -1), FeatureGraphTestBoard.Rotated(SampleTiles.CityEndWithPennant, 2)),
            (new(0, 0), SampleTiles.CityAcross),
            (new(0, 1), SampleTiles.CityEnd)));
        MeeplePlacement onCity = Meeple(First, City(new(0, 0)));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), [onCity]);

        Assert.Equal(1, result.PennantCount);
        // 3 плитки × 2 + 1 герб × 2 = 8 очков.
        Assert.Equal(8, Assert.Single(result.Scorers).Points);
    }

    [Fact]
    public void ScoringReturnsAllMeeplesOnTheCityToTheirOwners()
    {
        BoardFeatureGraph graph = ThreeTileCity();
        MeeplePlacement firstMeeple = Meeple(First, City(new(0, -1)));
        MeeplePlacement secondMeeple = Meeple(Second, City(new(0, 1)));
        MeeplePlacement[] placements = [firstMeeple, secondMeeple];

        Assert.Equal(First.MeepleSupply - 1, MeeplePlacementValidator.CountAvailableMeeples(placements, First));

        CityScoreResult result = CityScoring.Score(graph, City(new(0, 0)), placements);
        MeeplePlacement[] remaining = placements.Except(result.MeeplesToReturn).ToArray();

        Assert.Equal(2, result.MeeplesToReturn.Count);
        Assert.Empty(remaining);
        Assert.Equal(First.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, First));
        Assert.Equal(Second.MeepleSupply, MeeplePlacementValidator.CountAvailableMeeples(remaining, Second));
    }

    [Fact]
    public void FollowerPlacedOnTheCompletingTileScoresImmediately()
    {
        BoardFeatureGraph graph = TwoTileCity();
        FeatureSegmentRef completingSegment = City(new(0, 1));

        // Город свободен: фигурку можно поставить на завершающую плитку и сразу получить очки.
        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], new(0, 1), completingSegment).IsAllowed);

        MeeplePlacement follower = Meeple(First, completingSegment);
        CityScoreResult result = CityScoring.Score(graph, completingSegment, [follower]);

        Assert.Equal(4, Assert.Single(result.Scorers).Points);
        Assert.Equal(new[] { follower }, result.MeeplesToReturn);
    }

    [Fact]
    public void UnknownSegmentIsRejected()
    {
        BoardFeatureGraph graph = TwoTileCity();

        Assert.Throws<ArgumentException>(() =>
            CityScoring.Score(graph, City(new(9, 9)), []));
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = TwoTileCity();

        Assert.Throws<ArgumentNullException>(() =>
            CityScoring.Score(null!, City(new(0, 0)), []));
        Assert.Throws<ArgumentNullException>(() =>
            CityScoring.Score(graph, City(new(0, 0)), null!));
    }
}