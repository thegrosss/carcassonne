using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Carcassonne.Tests.Features;
using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Xunit;

namespace Carcassonne.Tests.Meeples;

// Задача 2: проверка установки фигурки на заранее собранном поле.
public class MeeplePlacementValidatorTests
{
    // Одна дорога из трёх плиток: тупик, прямая, прямая.
    private static BoardFeatureGraph ThreeTileRoad() => Graph(
        (new(0, -1), SampleTiles.RoadEnd),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad));

    // Дорога, замкнутая средней плиткой: оба конца упираются в тупики.
    private static BoardFeatureGraph RoadCompletedByTheMiddleTile() => Graph(
        (new(0, -1), SampleTiles.RoadEnd),
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), Rotated(SampleTiles.RoadEnd, 2)));

    // Две независимые дороги из двух плиток каждая.
    private static BoardFeatureGraph TwoIndependentRoads() => Graph(
        (new(0, 0), SampleTiles.StraightRoad),
        (new(0, 1), SampleTiles.StraightRoad),
        (new(5, 0), SampleTiles.StraightRoad),
        (new(5, 1), SampleTiles.StraightRoad));

    // Перекрёсток с пристроенной с севера прямой дорогой.
    private static BoardFeatureGraph CrossroadsWithAttachedRoad() => Graph(
        (new(0, 0), SampleTiles.Crossroads),
        (new(0, -1), SampleTiles.StraightRoad));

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
    [InlineData("second", -1)]
    [InlineData("second", 0)]
    [InlineData("second", 1)]
    [InlineData("first", 1)]
    public void ForbidsPlacementWhenAnotherPartOfTheSameRoadIsOccupied(string owner, int y)
    {
        BoardFeatureGraph graph = ThreeTileRoad();
        // Фигурка второго игрока стоит в начале дороги, а плитку выкладывают в любой её точке.
        MeeplePlacement[] placements = [new(owner, Road(new(0, -1)))];

        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, First, placements, new(0, y), Road(new(0, y)));

        Assert.False(result.IsAllowed);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, result.Error);
        Assert.Contains(owner, result.Message);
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

    [Theory]
    [InlineData("worker", 3, 1)]
    [InlineData("second", 1, 0)]
    public void FiguresOnOtherRoadsOnlyUseTheirOwnersSupply(string owner, int supply, int used)
    {
        var graph = TwoIndependentRoads();
        var player = new Player("worker", supply);
        MeeplePlacement[] placements = [new(owner, Road(new(5, 0))), Meeple(Second, Road(new(5, 1)))];
        Assert.Equal(used, MeeplePlacementValidator.CountUsedMeeples(placements, player.Id));
        Assert.Equal(supply - used, MeeplePlacementValidator.CountAvailableMeeples(placements, player));
        Assert.True(MeeplePlacementValidator.Validate(graph, player, placements, new(0, 0), Road(new(0, 0))).IsAllowed);
    }

    [Fact]
    public void AnotherSegmentOfTheSameTileDoesNotBlockPlacement()
    {
        BoardFeatureGraph graph = Graph(
            (new(0, 0), SampleTiles.Crossroads));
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

    public static TheoryData<TileDefinition, string, string> SeparateFeatures => new()
    {
        { SampleTiles.Monastery, "monastery", "field" },
        { SampleTiles.SplitCities, "north-city", "south-city" },
        { SampleTiles.StraightRoad, "west-field", "east-field" }
    };

    [Theory]
    [MemberData(nameof(SeparateFeatures))]
    public void OnlyTheOccupiedFeatureIsBlocked(TileDefinition tile, string featureId, string otherId)
    {
        BoardPosition cell = new(0, 0);
        var graph = Graph((cell, tile));
        var target = new FeatureSegmentRef(cell, featureId);
        var other = new FeatureSegmentRef(cell, otherId);

        Assert.True(MeeplePlacementValidator.Validate(graph, First, [], cell, target).IsAllowed);
        Assert.True(MeeplePlacementValidator.Validate(graph, First, [Meeple(Second, other)], cell, target).IsAllowed);
        var blocked = MeeplePlacementValidator.Validate(graph, First, [Meeple(Second, target)], cell, target);
        Assert.Equal(MeeplePlacementError.FeatureOccupied, blocked.Error);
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
