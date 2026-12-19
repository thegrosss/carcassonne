using System.Collections.ObjectModel;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

public sealed class GameSnapshot
{
    // Копируем изменяемые коллекции до запуска фонового поиска.
    internal GameSnapshot(GameState state)
    {
        Board = new ReadOnlyDictionary<BoardPosition, TileDefinition>(new Dictionary<BoardPosition, TileDefinition>(state.Board));
        Scores = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(state.Scores, StringComparer.Ordinal));
        DrawPile = Array.AsReadOnly(state.Deck.Remaining.ToArray());
        Meeples = Array.AsReadOnly(state.Meeples.ToArray());
        Players = state.Players;
        CurrentPlayerIndex = state.CurrentPlayerIndex;
        Phase = state.CurrentPhase;
        PlacedTilePosition = state.PlacedTilePosition;
        StartTile = state.StartTile;
        StartPosition = state.StartPosition;
    }

    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board { get; }
    public TileDefinition StartTile { get; }
    public BoardPosition StartPosition { get; }
    public IReadOnlyList<TileDefinition> DrawPile { get; }
    public IReadOnlyList<Player> Players { get; }
    public int CurrentPlayerIndex { get; }
    public Player CurrentPlayer => Players[CurrentPlayerIndex];
    public TurnPhase Phase { get; }
    public BoardPosition? PlacedTilePosition { get; }
    public IReadOnlyList<MeeplePlacement> Meeples { get; }
    public IReadOnlyDictionary<string, int> Scores { get; }

    public IReadOnlyList<string> Winners
    {
        get
        {
            if (Phase != TurnPhase.Finished)
                return [];

            int bestScore = Scores.Values.Max();
            return Players.Where(player => Scores[player.Id] == bestScore).Select(player => player.Id).ToArray();
        }
    }

    public TileDefinition? PlacedTile => PlacedTilePosition is { } pos ? Board.GetValueOrDefault(pos) : null;
    public int PlacedTileCount => Board.Count;
    public TileDefinition? CurrentTile =>
        Phase == TurnPhase.PlaceTile && DrawPile.Count > 0 ? DrawPile[0] : null;

    public BoardFeatureGraph BuildFeatureGraph() => BoardFeatureGraph.Build(Board);

    public TilePlacementResult ValidatePlacement(TilePlacement placement)
    {
        TileDefinition tile = CurrentTile ??
            throw new InvalidOperationException("В снимке нет плитки для выкладывания.");

        return TilePlacementValidator.Validate(
            Board,
            placement.Position,
            TileRotation.Rotate(tile, placement.RotationDegrees));
    }

    public IReadOnlyList<TilePlacement> FindLegalPlacements() =>
        CurrentTile is { } tile ? TilePlacementValidator.FindLegalPlacements(Board, tile) : [];

    public IReadOnlyList<FeatureSegmentRef> FindAvailableMeeplePlacements()
    {
        if (Phase != TurnPhase.PlaceMeeple || PlacedTilePosition is not { } cell)
            return [];

        var graph = BuildFeatureGraph();
        return graph.GetSegmentsAt(cell)
            .Where(segment => MeeplePlacementValidator.Validate(graph, CurrentPlayer, Meeples, cell, segment).IsAllowed)
            .ToList().AsReadOnly();
    }

    public override string ToString()
    {
        string deck = DrawPile.Count > 0 ? DrawPile[0].Id : "пусто";
        return $"Снимок: игроков {Players.Count}, плиток на поле {Board.Count}, " +
            $"в колоде {DrawPile.Count} (следующая '{deck}'), этап «{TurnPhaseDescription.Describe(Phase)}»";
    }
}
