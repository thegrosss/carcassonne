using Carcassonne.Application.Game;
using Carcassonne.Core.Board;
using Carcassonne.Core.Game;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

internal static class TestTurns
{
    internal static readonly BoardPosition South = new(0, 1);
    internal static readonly BoardPosition North = new(0, -1);
    internal static readonly BoardPosition West = new(-1, 0);
    internal static readonly BoardPosition East = new(1, 0);
    internal const int RoadToEast = 270;
    internal const int RoadToWest = 90;

    internal static GameState StartGame(params TileDefinition[] tiles) =>
        GameState.Start(new GameSetup([new Player("red"), new Player("blue")], tiles));

    internal static GameSession Session(params TileDefinition[] tiles) => new(StartGame(tiles));

    internal static void Play(GameState state, BoardPosition cell, int angle = 0, string? feature = null)
    {
        Assert.True(state.PlaceTile(new(cell, angle)).IsAllowed);
        if (feature is null)
            state.SkipMeeple();
        else
            Assert.True(state.PlaceMeeple(new(cell, feature)).IsAllowed);
        state.PassTurn();
    }

    internal static string[] DrawAll(TileDeck deck)
    {
        var drawn = new List<string>();
        while (deck.TryDraw(out TileDefinition? tile))
            drawn.Add(tile.Id);

        return [.. drawn];
    }

    internal static void AssertUnchanged(GameState state, Action attempt)
    {
        var before = state.CaptureSnapshot();
        var moves = state.Moves.ToArray();
        var scoring = state.LastScoringResults;
        attempt();
        Assert.Equal(before.CurrentPlayerIndex, state.CurrentPlayerIndex);
        Assert.Equal(before.Players, state.Players);
        Assert.Equal(before.Phase, state.CurrentPhase);
        Assert.Equal(before.PlacedTilePosition, state.PlacedTilePosition);
        Assert.Equal(before.DrawPile, state.Deck.Remaining);
        Assert.Equal(before.Board.ToArray(), state.Board.ToArray());
        Assert.Equal(before.Scores.ToArray(), state.Scores.ToArray());
        Assert.Equal(before.Meeples, state.Meeples);
        Assert.Equal(moves, state.Moves);
        Assert.Same(scoring, state.LastScoringResults);
    }
}
