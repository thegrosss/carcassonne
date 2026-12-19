using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Game.TestTurns;
using Xunit;

namespace Carcassonne.Tests.Game;

public class TurnPhaseTests
{
    private readonly GameState state = StartGame(SampleTiles.RoadEnd, SampleTiles.Monastery);

    [Fact]
    public void TheTileIsPlacedWithTheRequestedRotation()
    {
        Assert.True(state.PlaceTile(new TilePlacement(West, RoadToEast)).IsAllowed);

        TileDefinition placed = state.Board[West];
        Assert.Equal(TileTerrain.Road, placed.GetSide(TileSide.East));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.North));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.South));
        Assert.Equal(TileTerrain.Field, placed.GetSide(TileSide.West));
    }

    [Theory]
    [InlineData("monastery")]
    [InlineData("field")]
    public void APlayerMayClaimAnyFreeFeatureOfThePlacedTile(string featureId)
    {
        GameState state = StartGame(SampleTiles.Monastery, SampleTiles.Monastery);
        Assert.True(state.PlaceTile(new TilePlacement(South, 0)).IsAllowed);

        PlacementResult result = state.PlaceMeeple(new FeatureSegmentRef(South, featureId));

        Assert.True(result.IsAllowed);
        Assert.Equal(featureId, Assert.Single(state.Meeples).Segment.FeatureId);
    }
}
