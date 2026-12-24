using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Features.FeatureGraphTestBoard;
using Xunit;

namespace Carcassonne.Tests.Meeples;

public class MeeplePlacementValidatorTests
{
    [Theory]
    [InlineData("second", -1)]
    [InlineData("second", 0)]
    [InlineData("second", 1)]
    [InlineData("first", 1)]
    public void AConnectedRoadWithAMeepleIsOccupied(string owner, int y)
    {
        var board = Graph((new(0, -1), SampleTiles.RoadEnd),
            (new(0, 0), SampleTiles.StraightRoad), (new(0, 1), SampleTiles.StraightRoad));
        var target = Road(new(0, y));
        Assert.True(board.ValidateMeeple(First, [], target.Position, target).IsAllowed);

        var result = board.ValidateMeeple(First, [new(owner, Road(new(0, -1)))], target.Position, target);
        Assert.Equal(PlacementError.FeatureOccupied, result.Error);
        Assert.Contains(owner, result.Message);
    }

    [Theory]
    [InlineData(0, false, 0, false)]
    [InlineData(1, true, 1, false)]
    [InlineData(3, true, 1, true)]
    [InlineData(1, false, 0, true)]
    public void SupplyCountsOnlyThePlayersOwnMeeples(int supply, bool own, int used, bool allowed)
    {
        var board = Graph((new(0, 0), SampleTiles.StraightRoad), (new(5, 0), SampleTiles.StraightRoad));
        var player = new Player("worker", supply);
        MeeplePlacement[] placements = [new(own ? player.Id : Second.Id, Road(new(5, 0)))];

        Assert.Equal(used, player.UsedMeeples(placements));
        Assert.Equal(supply - used, player.AvailableMeeples(placements));
        Assert.Equal(allowed, board.ValidateMeeple(player, placements, new(0, 0), Road(new(0, 0))).IsAllowed);
        Assert.Empty(board.GetGroup(Road(new(0, 0))).GetMeeples(placements));
        Assert.Single(board.GetGroup(Road(new(5, 0))).GetMeeples(placements));
    }

    [Fact]
    public void MeepleBlocksOnlyItsBranchOfACrossroads()
    {
        var board = Graph((new(0, 0), SampleTiles.Crossroads), (new(0, -1), SampleTiles.StraightRoad));
        MeeplePlacement[] placements = [Meeple(Second, Road(new(0, -1)))];

        Assert.Equal(PlacementError.FeatureOccupied,
            board.ValidateMeeple(First, placements, new(0, 0), Road(new(0, 0), "road-north")).Error);
        Assert.True(board.ValidateMeeple(First, placements, new(0, 0), Road(new(0, 0), "road-south")).IsAllowed);
    }

    public static TheoryData<TileDefinition, string, string> SeparateFeatures => new()
    {
        { SampleTiles.Monastery, "monastery", "field" },
        { SampleTiles.SplitCities, "north-city", "south-city" },
        { SampleTiles.StraightRoad, "west-field", "east-field" },
        { SampleTiles.Crossroads, "road-north", "road-east" }
    };

    [Theory]
    [MemberData(nameof(SeparateFeatures))]
    public void OnlyTheOccupiedFeatureIsBlocked(TileDefinition tile, string featureId, string otherId)
    {
        BoardPosition cell = new(0, 0);
        var board = Graph((cell, tile));
        var target = new FeatureSegmentRef(cell, featureId);
        var other = new FeatureSegmentRef(cell, otherId);

        Assert.True(board.ValidateMeeple(First, [], cell, target).IsAllowed);
        Assert.True(board.ValidateMeeple(First, [Meeple(Second, other)], cell, target).IsAllowed);
        Assert.Equal(PlacementError.FeatureOccupied,
            board.ValidateMeeple(First, [Meeple(Second, target)], cell, target).Error);
    }
}
