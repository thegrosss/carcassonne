using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;

namespace Carcassonne.Application.Game;

public sealed class GameSession(GameState state)
{
    public GameState State { get; } = state ?? throw new ArgumentNullException(nameof(state));

    public GameSession(GameSetup setup) : this(GameState.Start(setup)) { }

    public GameSnapshot Snapshot() => State.CaptureSnapshot();

    public GameActionResult PlaceTile(TilePlacement placement)
    {
        if (State.CurrentPhase != TurnPhase.PlaceTile)
            return WrongPhase("выкладывать плитку");
        if (State.CurrentTile is null)
            return GameActionResult.Failure(State, "В колоде не осталось плиток — выкладывать нечего.");
        if (placement.RotationDegrees % 90 != 0)
            return GameActionResult.Failure(State, "Поворот плитки задаётся углом, кратным 90 градусам.");

        var result = State.PlaceTile(placement);
        return result.IsAllowed ? GameActionResult.Success(State) : GameActionResult.Failure(State, result.Message!);
    }

    public GameActionResult DiscardTile()
    {
        if (State.CurrentPhase != TurnPhase.PlaceTile)
            return WrongPhase("сбросить плитку");
        if (!State.TryDiscardTile(out var error))
            return GameActionResult.Failure(State, error!);

        return State.CurrentPhase == TurnPhase.Finished
            ? GameActionResult.Success(State, State.LastScoringResults)
            : GameActionResult.Success(State);
    }

    public GameActionResult PlaceMeeple(FeatureSegmentRef segment)
    {
        if (State.CurrentPhase != TurnPhase.PlaceMeeple)
            return WrongPhase("ставить фигурку");
        if (!State.Board.TryGetValue(segment.Position, out var tile) || !tile.Features.Any(f => f.Id == segment.FeatureId))
            return GameActionResult.Failure(State, $"На клетке ({segment.Position.X}, {segment.Position.Y}) нет участка '{segment.FeatureId}'.");

        var result = State.PlaceMeeple(segment);
        return result.IsAllowed ? GameActionResult.Success(State) : GameActionResult.Failure(State, result.Message!);
    }

    public GameActionResult SkipMeeple()
    {
        if (State.CurrentPhase != TurnPhase.PlaceMeeple)
            return WrongPhase("пропустить фигурку");
        State.SkipMeeple();
        return GameActionResult.Success(State);
    }

    public GameActionResult PassTurn()
    {
        if (State.CurrentPhase != TurnPhase.PassTurn)
            return WrongPhase("передать ход");
        State.PassTurn();
        return GameActionResult.Success(State, State.LastScoringResults);
    }

    public Task<IReadOnlyList<TilePlacement>> FindLegalPlacementsAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot();
        if (snapshot.CurrentTile is null)
            return Task.FromResult<IReadOnlyList<TilePlacement>>([]);
        return Task.Run(snapshot.FindLegalPlacements, cancellationToken);
    }

    public Task<IReadOnlyList<FeatureSegmentRef>> FindAvailableMeeplePlacementsAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot();
        if (snapshot.Phase != TurnPhase.PlaceMeeple || snapshot.PlacedTilePosition is null)
            return Task.FromResult<IReadOnlyList<FeatureSegmentRef>>([]);
        return Task.Run(snapshot.FindAvailableMeeplePlacements, cancellationToken);
    }

    private GameActionResult WrongPhase(string action)
    {
        string error = State.CurrentPhase == TurnPhase.Finished
            ? "Партия завершена. В колоде не осталось плиток."
            : $"Сейчас нельзя {action}: идёт этап «{TurnPhaseDescription.Describe(State.CurrentPhase)}».";
        return GameActionResult.Failure(State, error);
    }
}
