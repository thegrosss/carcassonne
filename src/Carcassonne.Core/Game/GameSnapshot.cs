using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

// Независимая копия текущего состояния для интерфейса и фонового поиска.
public sealed class GameSnapshot(GameState state)
{
    private readonly GameBoard _gameBoard = new(state.Board);
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board => _gameBoard.Tiles;
    public TileDefinition StartTile { get; } = state.StartTile;
    public BoardPosition StartPosition { get; } = state.StartPosition;
    public IReadOnlyList<TileDefinition> DrawPile { get; } = [.. state.Deck.Remaining];
    public IReadOnlyList<Player> Players { get; } = state.Players;
    public int CurrentPlayerIndex { get; } = state.CurrentPlayerIndex;
    public Player CurrentPlayer => Players[CurrentPlayerIndex];
    public TurnPhase Phase { get; } = state.CurrentPhase;
    public BoardPosition? PlacedTilePosition { get; } = state.PlacedTilePosition;
    public IReadOnlyList<MeeplePlacement> Meeples { get; } = [.. state.Meeples];
    public IReadOnlyDictionary<string, int> Scores { get; } = new Dictionary<string, int>(state.Scores);

    public IReadOnlyList<string> Winners
    {
        get
        {
            if (Phase != TurnPhase.Finished)
                return [];

            int bestScore = Scores.Values.Max();
            return [.. Players.Where(player => Scores[player.Id] == bestScore).Select(player => player.Id)];
        }
    }

    public TileDefinition? PlacedTile => PlacedTilePosition is { } pos ? Board[pos] : null;
    public int PlacedTileCount => Board.Count;
    public TileDefinition? CurrentTile => Phase == TurnPhase.PlaceTile ? DrawPile.FirstOrDefault() : null;

    public IReadOnlyList<TilePlacement> FindLegalPlacements() =>
        CurrentTile is { } tile ? _gameBoard.FindLegalPlacements(tile) : [];

    public IReadOnlyList<FeatureSegmentRef> FindAvailableMeeplePlacements()
    {
        if (Phase != TurnPhase.PlaceMeeple)
            return [];

        var cell = PlacedTilePosition!.Value;
        return [.. _gameBoard.GetSegmentsAt(cell).Where(segment => _gameBoard.ValidateMeeple(CurrentPlayer, Meeples, cell, segment).IsAllowed)];
    }
}
