using System.Collections.ObjectModel;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

public sealed class GameState
{
    private readonly Dictionary<BoardPosition, TileDefinition> board;
    private readonly Dictionary<string, int> scores;
    private readonly List<MeeplePlacement> meeples;
    private readonly List<GameMove> moves = [];

    private GameState(GameSetup setup)
    {
        Setup = setup;
        Moves = moves.AsReadOnly();
        Deck = TileDeck.FromOrder(setup.DrawPile);
        if (Deck.IsEmpty)
            CurrentPhase = TurnPhase.Finished;

        // Стартовая плитка кладётся на поле до начала партии (правила, п. 2).
        board = new Dictionary<BoardPosition, TileDefinition> { [StartPosition] = StartTile };
        Board = new ReadOnlyDictionary<BoardPosition, TileDefinition>(board);

        // Ни один игрок ещё не выставил фигурку, у всех ноль очков.
        meeples = [];
        Meeples = meeples.AsReadOnly();

        scores = Players.ToDictionary(player => player.Id, _ => 0, StringComparer.Ordinal);

        Scores = new ReadOnlyDictionary<string, int>(scores);
    }

    public static GameState Start(GameSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        return new GameState(setup);
    }

    public GameSetup Setup { get; }
    public IReadOnlyList<GameMove> Moves { get; }
    public IReadOnlyList<Player> Players => Setup.Players;
    public int CurrentPlayerIndex { get; private set; }
    public Player CurrentPlayer => Players[CurrentPlayerIndex];
    public TurnPhase CurrentPhase { get; private set; } = TurnPhase.PlaceTile;

    public TileDefinition? CurrentTile =>
        CurrentPhase == TurnPhase.PlaceTile && Deck.TryPeek(out TileDefinition? tile) ? tile : null;

    public BoardPosition? PlacedTilePosition { get; private set; }
    public TileDefinition StartTile => Setup.StartTile;
    public BoardPosition StartPosition => Setup.StartPosition;
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board { get; }
    public TileDeck Deck { get; }
    public int PlacedTileCount => board.Count;
    public IReadOnlyList<MeeplePlacement> Meeples { get; }
    public IReadOnlyDictionary<string, int> Scores { get; }

    // В последнем ходу сюда входят и итоговые начисления.
    public IReadOnlyList<FeatureScoreResult> LastScoringResults { get; private set; } = [];

    public int GetScore(string playerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playerId);

        return scores.TryGetValue(playerId, out int points)
            ? points
            : throw new KeyNotFoundException($"В партии нет игрока '{playerId}'.");
    }

    public TilePlacementResult PlaceTile(TilePlacement placement)
    {
        EnsurePhase(TurnPhase.PlaceTile, "выложить плитку");

        TileDefinition tile = CurrentTile ??
            throw new InvalidOperationException("В колоде не осталось плиток — выкладывать нечего.");

        TileDefinition rotated = TileRotation.Rotate(tile, placement.RotationDegrees);
        TilePlacementResult result = TilePlacementValidator.Validate(Board, placement.Position, rotated);
        if (!result.IsAllowed)
            return result;

        board[placement.Position] = rotated;
        Deck.Draw();
        PlacedTilePosition = placement.Position;
        CurrentPhase = TurnPhase.PlaceMeeple;
        moves.Add(new GameMove(MoveKind.PlaceTile, placement));

        return result;
    }

    public void DiscardTile()
    {
        if (!TryDiscardTile(out var error))
            throw new InvalidOperationException(error);
    }

    public bool TryDiscardTile(out string? error)
    {
        EnsurePhase(TurnPhase.PlaceTile, "сбросить плитку");
        if (CurrentTile is not { } tile)
            error = "В колоде не осталось плиток — сбрасывать нечего.";
        else if (TilePlacementValidator.FindLegalPlacements(Board, tile).Count > 0)
            error = "Эту плитку есть куда выложить — сбрасывать её нельзя.";
        else
            error = null;

        if (error is not null)
            return false;

        Deck.Draw();
        if (Deck.IsEmpty)
            FinishGame(BoardFeatureGraph.Build(Board), []);
        moves.Add(new GameMove(MoveKind.DiscardTile));
        return true;
    }

    public MeeplePlacementResult PlaceMeeple(FeatureSegmentRef segment)
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "поставить фигурку");

        BoardPosition placedTile = PlacedTilePosition ??
            throw new InvalidOperationException("Плитка этого хода ещё не выложена.");

        BoardFeatureGraph graph = BoardFeatureGraph.Build(Board);
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, CurrentPlayer, Meeples, placedTile, segment);
        if (!result.IsAllowed)
            return result;

        meeples.Add(new MeeplePlacement(CurrentPlayer.Id, segment));
        CurrentPhase = TurnPhase.PassTurn;
        moves.Add(new GameMove(MoveKind.PlaceMeeple, FeatureId: segment.FeatureId));

        return result;
    }

    public void SkipMeeple()
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "пропустить установку фигурки");
        CurrentPhase = TurnPhase.PassTurn;
        moves.Add(new GameMove(MoveKind.SkipMeeple));
    }

    public void PassTurn()
    {
        EnsurePhase(TurnPhase.PassTurn, "передать ход");

        var graph = BoardFeatureGraph.Build(Board);
        var completed = TurnScoring.CollectCompletedFeatures(graph, PlacedTilePosition!.Value, Meeples);
        foreach (var result in completed)
            ApplyScoring(result);
        PlacedTilePosition = null;
        if (Deck.IsEmpty)
        {
            FinishGame(graph, completed);
        }
        else
        {
            LastScoringResults = completed;
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
            CurrentPhase = TurnPhase.PlaceTile;
        }
        moves.Add(new GameMove(MoveKind.PassTurn));
    }

    private void FinishGame(BoardFeatureGraph graph, IReadOnlyList<FeatureScoreResult> completed)
    {
        var finalScores = FinalScoring.Collect(graph, Meeples);
        foreach (var result in finalScores)
            ApplyScoring(result);

        meeples.RemoveAll(meeple => graph.GetGroup(meeple.Segment).Type != TileFeatureType.Field);
        LastScoringResults = [.. completed, .. finalScores];
        CurrentPhase = TurnPhase.Finished;
    }

    private void ApplyScoring(FeatureScoreResult result)
    {
        foreach (PlayerScore scorer in result.Scorers)
            scores[scorer.PlayerId] += scorer.Points;

        foreach (MeeplePlacement meeple in result.MeeplesToReturn)
            meeples.Remove(meeple);
    }

    private void EnsurePhase(TurnPhase expected, string action)
    {
        if (CurrentPhase == expected)
            return;

        throw new InvalidOperationException(
            $"Нельзя {action}: сейчас этап «{TurnPhaseDescription.Describe(CurrentPhase)}», " +
            $"а нужен «{TurnPhaseDescription.Describe(expected)}».");
    }

    public GameSnapshot CaptureSnapshot() => new(this);

    public override string ToString() =>
        $"Партия: игроков {Players.Count}, плиток на поле {board.Count}, в колоде {Deck.Count}, " +
        $"ход '{CurrentPlayer.Id}', этап «{TurnPhaseDescription.Describe(CurrentPhase)}»";
}
