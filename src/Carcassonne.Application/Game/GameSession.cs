using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;

namespace Carcassonne.Application.Game;

public sealed class GameSession(GameState state)
{
    public GameState State { get; } = state;
    public GameSession(GameSetup setup) : this(new GameState(setup)) { }
    public GameSnapshot Snapshot() => State.CaptureSnapshot();

    public GameActionResult PlaceTile(TilePlacement placement) => Run(() => State.PlaceTile(placement).Message);
    public GameActionResult PlaceMeeple(FeatureSegmentRef segment) => Run(() => State.PlaceMeeple(segment).Message);

    public GameActionResult DiscardTile() => Run(() =>
    {
        State.DiscardTile();
        return null;
    });

    public GameActionResult SkipMeeple() => Run(() =>
    {
        State.SkipMeeple();
        return null;
    });

    public GameActionResult PassTurn() => Run(() =>
    {
        State.PassTurn();
        return null;
    }, scored: true);

    // Интерфейс получает сообщение об ошибке, даже когда ядро отклоняет весь ход.
    private GameActionResult Run(Func<string?> action, bool scored = false)
    {
        try
        {
            string? error = action();
            return new(State, error, error is null && (scored || State.CurrentPhase == TurnPhase.Finished) ? State.LastScoringResults : []);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return new(State, ex.Message, []);
        }
    }

    public Task<IReadOnlyList<TilePlacement>> FindLegalPlacementsAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot();
        return snapshot.CurrentTile is null
            ? Task.FromResult<IReadOnlyList<TilePlacement>>([])
            : Task.Run(snapshot.FindLegalPlacements, cancellationToken);
    }

}
