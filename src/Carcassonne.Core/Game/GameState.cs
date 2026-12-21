using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

public sealed class GameState
{
    private readonly GameBoard _gameBoard;
    private readonly Dictionary<string, int> _scores;
    private readonly List<MeeplePlacement> _meeples = [];
    private readonly List<GameMove> _moves = [];

    public GameState(GameSetup setup)
    {
        Setup = setup;
        Deck = new TileDeck(setup.DrawPile);
        _gameBoard = new GameBoard(new Dictionary<BoardPosition, TileDefinition> { [StartPosition] = StartTile });
        _scores = Players.ToDictionary(player => player.Id, _ => 0);
        CurrentPhase = Deck.IsEmpty ? TurnPhase.Finished : TurnPhase.PlaceTile;
    }

    public GameSetup Setup { get; }
    public IReadOnlyList<GameMove> Moves => _moves;
    public IReadOnlyList<Player> Players => Setup.Players;
    public int CurrentPlayerIndex { get; private set; }
    public Player CurrentPlayer => Players[CurrentPlayerIndex];
    public TurnPhase CurrentPhase { get; private set; }
    public TileDefinition? CurrentTile => CurrentPhase == TurnPhase.PlaceTile ? Deck.Remaining.FirstOrDefault() : null;
    public BoardPosition? PlacedTilePosition { get; private set; }
    public TileDefinition StartTile => Setup.StartTile;
    public BoardPosition StartPosition => Setup.StartPosition;
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board => _gameBoard.Tiles;
    public TileDeck Deck { get; }
    public int PlacedTileCount => Board.Count;
    public IReadOnlyList<MeeplePlacement> Meeples => _meeples;
    public IReadOnlyDictionary<string, int> Scores => _scores;
    public IReadOnlyList<FeatureScoreResult> LastScoringResults { get; private set; } = [];

    public int GetScore(string playerId) => _scores[playerId];

    public PlacementResult PlaceTile(TilePlacement placement)
    {
        EnsurePhase(TurnPhase.PlaceTile, "выкладывать плитку");
        var tile = CurrentTile!.Rotate(placement.RotationDegrees);
        var result = _gameBoard.ValidatePlacement(placement.Position, tile);
        if (!result.IsAllowed)
            return result;

        _gameBoard.AddTile(placement.Position, tile);
        Deck.Draw();
        PlacedTilePosition = placement.Position;
        CurrentPhase = TurnPhase.PlaceMeeple;
        _moves.Add(new(MoveKind.PlaceTile, placement));
        return result;
    }

    public void DiscardTile()
    {
        EnsurePhase(TurnPhase.PlaceTile, "сбросить плитку");
        if (_gameBoard.FindLegalPlacements(CurrentTile!).Count > 0)
            throw new InvalidOperationException("Эту плитку есть куда выложить — сбрасывать её нельзя.");

        Deck.Draw();
        if (Deck.IsEmpty)
            FinishGame([]);
        _moves.Add(new(MoveKind.DiscardTile));
    }

    public PlacementResult PlaceMeeple(FeatureSegmentRef segment)
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "ставить фигурку");
        var result = _gameBoard.ValidateMeeple(CurrentPlayer, Meeples, PlacedTilePosition!.Value, segment);
        if (!result.IsAllowed)
            return result;

        _meeples.Add(new(CurrentPlayer.Id, segment));
        CurrentPhase = TurnPhase.PassTurn;
        _moves.Add(new(MoveKind.PlaceMeeple, FeatureId: segment.FeatureId));
        return result;
    }

    public void SkipMeeple()
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "пропустить фигурку");
        CurrentPhase = TurnPhase.PassTurn;
        _moves.Add(new(MoveKind.SkipMeeple));
    }

    public void PassTurn()
    {
        EnsurePhase(TurnPhase.PassTurn, "передать ход");
        var completed = new FeatureScoring(_gameBoard, Meeples).CompletedAt(PlacedTilePosition!.Value);
        ApplyScoring(completed);
        PlacedTilePosition = null;

        if (Deck.IsEmpty)
            FinishGame(completed);
        else
        {
            LastScoringResults = completed;
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
            CurrentPhase = TurnPhase.PlaceTile;
        }
        _moves.Add(new(MoveKind.PassTurn));
    }

    private void FinishGame(IReadOnlyList<FeatureScoreResult> completed)
    {
        var finalScores = new FeatureScoring(_gameBoard, Meeples).FinalScores();
        ApplyScoring(finalScores);
        _meeples.RemoveAll(meeple => _gameBoard.GetFeature(meeple.Segment).Type != TileFeatureType.Field);
        LastScoringResults = [.. completed, .. finalScores];
        CurrentPhase = TurnPhase.Finished;
    }

    private void ApplyScoring(IEnumerable<FeatureScoreResult> results)
    {
        foreach (var result in results)
        {
            foreach (var scorer in result.Scorers)
                _scores[scorer.PlayerId] += scorer.Points;
            foreach (var meeple in result.MeeplesToReturn)
                _meeples.Remove(meeple);
        }
    }

    private void EnsurePhase(TurnPhase expected, string action)
    {
        if (CurrentPhase == expected)
            return;

        if (CurrentPhase == TurnPhase.Finished)
            throw new InvalidOperationException("Партия завершена. В колоде не осталось плиток.");

        throw new InvalidOperationException($"Сейчас нельзя {action}: идёт этап «{PhaseName()}».");
    }

    private string PhaseName() => CurrentPhase switch
    {
        TurnPhase.PlaceTile => "выложить плитку",
        TurnPhase.PlaceMeeple => "поставить или пропустить фигурку",
        _ => "передать ход"
    };

    public GameSnapshot CaptureSnapshot() => new(this);
}
