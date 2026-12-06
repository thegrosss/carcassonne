using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using Xunit;

namespace Carcassonne.Tests.Meeples;

// Задача 2: проверка установки фигурки на заранее собранном поле.
public class MeeplePlacementValidatorTests
{
    private static readonly Player First = new("first");
    private static readonly Player Second = new("second");

    // Одна дорога из трёх плиток: тупик, прямая, прямая.
    private static BoardFeatureGraph ThreeTileRoad() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -1), SampleTiles.RoadEnd),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad)));

    // Дорога, замкнутая средней плиткой: оба конца упираются в тупики.
    private static BoardFeatureGraph RoadCompletedByTheMiddleTile() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, -1), SampleTiles.RoadEnd),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), FeatureGraphTestBoard.Rotated(SampleTiles.RoadEnd, 2))));

    // Две независимые дороги из двух плиток каждая.
    private static BoardFeatureGraph TwoIndependentRoads() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(5, 0), SampleTiles.StraightRoad),
        (new(5, 1), SampleTiles.StraightRoad)));

    // Перекрёсток с пристроенной с севера прямой дорогой.
    private static BoardFeatureGraph CrossroadsWithAttachedRoad() => BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
        (new(0, 0), SampleTiles.Crossroads),
        (new(0, -1), SampleTiles.StraightRoad)));

    private static FeatureSegmentRef Road(BoardPosition position, string featureId = "road") =>
        new(position, featureId);

    private static MeeplePlacement Meeple(Player player, FeatureSegmentRef segment) =>
        new(player.Id, segment);

    [Fact]
    public void AllowsPlacementOnAFreeRoadOfThePlacedTile()
    {
        BoardFeatureGraph graph = ThreeTileRoad();

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), Road(new(0, 0)));

        Assert.True(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.None, result.Error);
        Assert.Null(result.Message);
    }

    [Fact]
    public void ForbidsPlacementOnATileThatIsNotTheJustPlacedOne()
    {
        BoardFeatureGraph graph = ThreeTileRoad();

        // Дорога свободна, но фигурку предлагают поставить не на выложенную в этом ходу плитку.
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), Road(new(0, 1)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NotOnPlacedTile, result.Error);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    public void ForbidsPlacementWhenAnotherPartOfTheSameRoadIsOccupied(int x, int y)
    {
        BoardFeatureGraph graph = ThreeTileRoad();
        // Фигурка второго игрока стоит в начале дороги, а плитку выкладывают в любой её точке.
        MeeplePlacement[] placements = [Meeple(Second, Road(new(0, -1)))];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, placements, new(x, y), Road(new(x, y)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
        Assert.Contains(Second.Id, result.Message);
    }

    [Fact]
    public void ForbidsPlacementWhenThePlayerHasAMeepleOnTheSameRoad()
    {
        BoardFeatureGraph graph = ThreeTileRoad();
        MeeplePlacement[] placements = [Meeple(First, Road(new(0, -1)))];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 1), Road(new(0, 1)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
        Assert.Contains(First.Id, result.Message);
    }

    [Fact]
    public void ForbidsPlacementWhenThePlayerHasNoFreeMeeples()
    {
        BoardFeatureGraph graph = TwoIndependentRoads();
        var player = new Player("busy", meepleSupply: 1);
        // Единственная фигурка игрока уже стоит на другой, независимой дороге.
        MeeplePlacement[] placements = [Meeple(player, Road(new(5, 0)))];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, player, placements, new(0, 0), Road(new(0, 0)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NoMeeplesAvailable, result.Error);
        Assert.Contains(player.Id, result.Message);
    }

    [Fact]
    public void ForbidsPlacementWhenThePlayerHasNoMeeplesAtAll()
    {
        BoardFeatureGraph graph = ThreeTileRoad();
        var player = new Player("empty", meepleSupply: 0);

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, player, [], new(0, 0), Road(new(0, 0)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.NoMeeplesAvailable, result.Error);
    }

    [Fact]
    public void AllowsPlacementWhenThePlayersMeeplesStandOnAnotherRoad()
    {
        BoardFeatureGraph graph = TwoIndependentRoads();
        var player = new Player("worker", meepleSupply: 3);
        MeeplePlacement[] placements =
        [
            Meeple(player, Road(new(5, 0))),
            Meeple(Second, Road(new(5, 1)))
        ];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, player, placements, new(0, 0), Road(new(0, 0)));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void MeeplesOfOtherPlayersOnAnotherRoadDoNotBlockPlacement()
    {
        BoardFeatureGraph graph = TwoIndependentRoads();
        MeeplePlacement[] placements =
        [
            Meeple(Second, Road(new(5, 0))),
            Meeple(Second, Road(new(5, 1)))
        ];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 0), Road(new(0, 0)));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void MeeplesOfOtherPlayersDoNotSpendThePlayersSupply()
    {
        BoardFeatureGraph graph = TwoIndependentRoads();
        var player = new Player("worker", meepleSupply: 1);
        // Все фигурки на поле чужие и стоят на другой дороге.
        MeeplePlacement[] placements =
        [
            Meeple(Second, Road(new(5, 0))),
            Meeple(Second, Road(new(5, 1)))
        ];

        Assert.Equal(0, MeeplePlacementValidator.CountUsedMeeples(placements, player.Id));
        Assert.Equal(1, MeeplePlacementValidator.CountAvailableMeeples(placements, player));
        Assert.True(MeeplePlacementValidator.Validate(graph, player, placements, new(0, 0), Road(new(0, 0))).IsAllowed);
    }

    [Fact]
    public void AnotherSegmentOfTheSameTileDoesNotBlockPlacement()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Crossroads)));
        // На перекрёстке четыре независимые дороги: фигурка на восточной ветке
        // не мешает поставить фигурку на северную.
        MeeplePlacement[] placements = [Meeple(Second, Road(new(0, 0), "road-east"))];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 0), Road(new(0, 0), "road-north"));

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void MeeplesOnAnotherTileOfTheSameBranchBlockPlacement()
    {
        BoardFeatureGraph graph = CrossroadsWithAttachedRoad();
        // Фигурка стоит на пристроенной плитке, а проверяем ветку перекрёстка: это одна дорога.
        MeeplePlacement[] placements = [Meeple(Second, Road(new(0, -1)))];

        MeeplePlacementResult blocked =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 0), Road(new(0, 0), "road-north"));
        MeeplePlacementResult otherBranch =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, 0), Road(new(0, 0), "road-south"));

        Assert.Equal(MeeplePlacementError.FeatureOccupied, blocked.Error);
        Assert.True(otherBranch.IsAllowed);
    }

    [Fact]
    public void AllowsAFollowerOnARoadCompletedByThePlacedTile()
    {
        BoardFeatureGraph graph = RoadCompletedByTheMiddleTile();
        FeatureSegmentRef segment = Road(new(0, 0));

        // Дорога замкнулась этой же плиткой, но фигурку поставить можно: очки начисляются сразу.
        Assert.True(graph.GetGroup(segment).IsComplete);
        Assert.Equal(3, graph.GetGroup(segment).SegmentCount);

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), segment);

        Assert.True(result.IsAllowed);
    }

    [Fact]
    public void AllowsAFollowerOnAMonasteryOfThePlacedTileAndRejectsASecond()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.Monastery)));
        var monastery = new FeatureSegmentRef(new(0, 0), "monastery");
        var field = new FeatureSegmentRef(new(0, 0), "field");

        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), monastery).IsAllowed);

        // Чужая фигурка на поле этой же плитки монастырь не занимает.
        MeeplePlacement[] onField = [Meeple(Second, field)];
        Assert.True(MeeplePlacementValidator.Validate(graph, First, onField, new(0, 0), monastery).IsAllowed);

        // А фигурка на самом монастыре занимает его.
        MeeplePlacement[] onMonastery = [Meeple(Second, monastery)];
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, onMonastery, new(0, 0), monastery);

        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
    }

    [Fact]
    public void AllowsAFollowerOnACityOfThePlacedTileAndKeepsSplitCitiesApart()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.SplitCities)));
        var northCity = new FeatureSegmentRef(new(0, 0), "north-city");
        var southCity = new FeatureSegmentRef(new(0, 0), "south-city");

        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), northCity).IsAllowed);

        // Две независимые части города на одной плитке считаются раздельно.
        MeeplePlacement[] onSouth = [Meeple(Second, southCity)];
        Assert.True(MeeplePlacementValidator.Validate(graph, First, onSouth, new(0, 0), northCity).IsAllowed);

        MeeplePlacement[] onNorth = [Meeple(Second, northCity)];
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, onNorth, new(0, 0), northCity);

        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
    }

    [Fact]
    public void AllowsAFollowerOnAFieldOfThePlacedTileAndKeepsFieldsApart()
    {
        BoardFeatureGraph graph = BoardFeatureGraph.Build(FeatureGraphTestBoard.Create(
            (new(0, 0), SampleTiles.StraightRoad)));
        var westField = new FeatureSegmentRef(new(0, 0), "west-field");
        var eastField = new FeatureSegmentRef(new(0, 0), "east-field");

        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), westField).IsAllowed);

        // Поля по разные стороны дороги на одной плитке независимы.
        MeeplePlacement[] onEast = [Meeple(Second, eastField)];
        Assert.True(MeeplePlacementValidator.Validate(graph, First, onEast, new(0, 0), westField).IsAllowed);

        MeeplePlacement[] onWest = [Meeple(Second, westField)];
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, onWest, new(0, 0), westField);

        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
    }

    [Fact]
    public void FindPlacementsReturnsOnlyTheMeeplesOfTheRoad()
    {
        BoardFeatureGraph graph = TwoIndependentRoads();
        MeeplePlacement onFirstRoad = Meeple(First, Road(new(0, 1)));
        MeeplePlacement[] placements =
        [
            onFirstRoad,
            Meeple(Second, Road(new(5, 0))),
            Meeple(Second, Road(new(5, 1)))
        ];

        IReadOnlyList<MeeplePlacement> found =
            MeeplePlacementValidator.FindPlacements(placements, graph.GetGroup(Road(new(0, 0))));

        Assert.Single(found);
        Assert.Equal(onFirstRoad, found[0]);
        Assert.Equal(2, MeeplePlacementValidator.FindPlacements(placements, graph.GetGroup(Road(new(5, 0)))).Count);
    }

    [Fact]
    public void AvailableMeeplesCountOnlyThePlayersOwnMeeples()
    {
        var player = new Player("worker", meepleSupply: 3);
        MeeplePlacement[] placements =
        [
            Meeple(player, Road(new(0, 0))),
            Meeple(player, Road(new(5, 0))),
            Meeple(Second, Road(new(0, 1))),
            Meeple(Second, Road(new(5, 1))),
            Meeple(Second, Road(new(9, 9)))
        ];

        Assert.Equal(2, MeeplePlacementValidator.CountUsedMeeples(placements, player.Id));
        Assert.Equal(1, MeeplePlacementValidator.CountAvailableMeeples(placements, player));
        Assert.Equal(3, MeeplePlacementValidator.CountAvailableMeeples([], player));
    }

    [Fact]
    public void UsedMeeplesCountEachSegmentOnce()
    {
        var player = new Player("worker", meepleSupply: 2);
        MeeplePlacement[] placements =
        [
            Meeple(player, Road(new(0, 0))),
            Meeple(player, Road(new(0, 0)))
        ];

        Assert.Equal(1, MeeplePlacementValidator.CountUsedMeeples(placements, player.Id));
        Assert.Equal(1, MeeplePlacementValidator.CountAvailableMeeples(placements, player));
    }

    [Fact]
    public void SegmentThatIsNotOnTheBoardIsRejected()
    {
        BoardFeatureGraph graph = ThreeTileRoad();

        Assert.Throws<ArgumentException>(() =>
            MeeplePlacementValidator.Validate(graph, First, [], new(0, 0), Road(new(9, 9))));
    }

    [Fact]
    public void NullArgumentsAreRejected()
    {
        BoardFeatureGraph graph = ThreeTileRoad();

        Assert.Throws<ArgumentNullException>(() =>
            MeeplePlacementValidator.Validate(null!, First, [], new(0, 0), Road(new(0, 0))));
        Assert.Throws<ArgumentNullException>(() =>
            MeeplePlacementValidator.Validate(graph, null!, [], new(0, 0), Road(new(0, 0))));
        Assert.Throws<ArgumentNullException>(() =>
            MeeplePlacementValidator.Validate(graph, First, null!, new(0, 0), Road(new(0, 0))));
    }
}
