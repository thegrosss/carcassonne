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
    public GameActionResult PassTurn() => Run(State.PassTurn, scored: true);

    private GameActionResult Run(Action action, bool scored = false) => Run(() =>
    {
        action();
        return null;
    }, scored);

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
        if (State.CurrentTile is not { } tile)
            return Task.FromResult<IReadOnlyList<TilePlacement>>([]);

        var board = new GameBoard(State.Board);
        return Task.Run(() => board.FindLegalPlacements(tile), cancellationToken);
    }
}
