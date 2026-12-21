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

    public GameActionResult DiscardTile() => Run(State.DiscardTile);
    public GameActionResult SkipMeeple() => Run(State.SkipMeeple);
    public GameActionResult PassTurn() => Run(State.PassTurn, includeScoring: true);

    private GameActionResult Run(Action action, bool includeScoring = false) => Run(() =>
    {
        action();
        return null;
    }, includeScoring);

    // Интерфейс получает сообщение об ошибке, даже когда ядро отклоняет весь ход.
    private GameActionResult Run(Func<string?> action, bool includeScoring = false)
    {
        try
        {
            string? error = action();
            if (error is not null)
                return new(State, error, []);

            var scoring = includeScoring || State.CurrentPhase == TurnPhase.Finished ? State.LastScoringResults : [];
            return new(State, null, scoring);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            return new(State, ex.Message, []);
        }
    }

    public Task<IReadOnlyList<TilePlacement>> FindLegalPlacementsAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot();
        if (snapshot.CurrentTile is null)
            return Task.FromResult<IReadOnlyList<TilePlacement>>([]);

        return Task.Run(snapshot.FindLegalPlacements, cancellationToken);
    }
}
