using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Сброс плитки, которой некуда лечь: правила, «Как выложить квадрат».
public class DiscardTileTests
{
    // Стартовая плитка — монастырь: перекрёстку (все стороны дорога) некуда лечь, дороге есть куда.
    private static GameState State(params TileDefinition[] drawPile) =>
        GameState.Start(new GameSetup(
            [new Player("red"), new Player("blue")],
            drawPile,
            SampleTiles.Monastery));

    [Fact]
    public void DiscardTileTakesTheNextTileAndKeepsThePhase()
    {
        GameState state = State(SampleTiles.Crossroads, SampleTiles.StraightRoad);
        Assert.Empty(state.CaptureSnapshot().FindLegalPlacements());

        state.DiscardTile();

        Assert.Equal(TurnPhase.PlaceTile, state.CurrentPhase);
        Assert.Same(SampleTiles.StraightRoad, state.CurrentTile);
        Assert.DoesNotContain(state.Deck.Remaining, tile => ReferenceEquals(tile, SampleTiles.Crossroads));
        Assert.Single(state.Board);
    }

    [Fact]
    public void DiscardTileKeepsATileThatHasAPlace()
    {
        GameState state = State(SampleTiles.StraightRoad, SampleTiles.Monastery);

        Assert.Throws<InvalidOperationException>(state.DiscardTile);

        Assert.Same(SampleTiles.StraightRoad, state.CurrentTile);
        Assert.Equal(2, state.Deck.Count);
    }

    [Fact]
    public void DiscardTileWhenTheDeckRunsOutIsAnError()
    {
        GameState state = State(SampleTiles.Crossroads);
        state.DiscardTile();

        Assert.Null(state.CurrentTile);
        Assert.Throws<InvalidOperationException>(state.DiscardTile);
    }

    [Fact]
    public void DiscardTileAfterTheTileIsPlacedIsAnError()
    {
        GameState state = State(SampleTiles.StraightRoad, SampleTiles.Monastery);
        state.PlaceTile(state.CaptureSnapshot().FindLegalPlacements()[0]);

        Assert.Throws<InvalidOperationException>(state.DiscardTile);
        Assert.Equal(TurnPhase.PlaceMeeple, state.CurrentPhase);
    }
}
