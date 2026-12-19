using Carcassonne.Core.Game;
using Carcassonne.Core.Scoring;

namespace Carcassonne.Application.Game;

public sealed class GameActionResult
{
    private GameActionResult(GameState state, string? error, IReadOnlyList<FeatureScoreResult> scoring)
    {
        State = state;
        Error = error;
        Scoring = scoring;
    }

    // Состояние партии после действия; при отказе — прежнее состояние.
    public GameState State { get; }

    // Причина отказа для интерфейса; null, если действие выполнено.
    public string? Error { get; }

    // Итоги подсчёта очков, начисленных действием: кто сколько получил и какие фигурки вернулись.
    // Пусто, если действие очков не начисляло.
    public IReadOnlyList<FeatureScoreResult> Scoring { get; }

    public bool IsSuccess => Error is null;

    public static GameActionResult Success(GameState state) => Success(state, []);

    public static GameActionResult Success(GameState state, IReadOnlyList<FeatureScoreResult> scoring)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(scoring);
        return new(state, null, scoring);
    }

    public static GameActionResult Failure(GameState state, string error)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new(state, error, []);
    }

    public override string ToString() => IsSuccess
        ? $"Действие выполнено, начислений: {Scoring.Count}."
        : $"Отказ: {Error}";
}
