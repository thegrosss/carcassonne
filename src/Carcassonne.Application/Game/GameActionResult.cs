using Carcassonne.Core.Game;

namespace Carcassonne.Application.Game;

/// <summary>
/// Результат действия игрока для интерфейса: состояние партии после попытки и причина отказа.
/// При отказе состояние остаётся таким же, каким было до действия.
/// </summary>
public sealed class GameActionResult
{
    private GameActionResult(GameState state, string? error)
    {
        State = state;
        Error = error;
    }

    // Состояние партии после действия; при отказе — прежнее состояние.
    public GameState State { get; }

    // Причина отказа для интерфейса; null, если действие выполнено.
    public string? Error { get; }

    public bool IsSuccess => Error is null;

    public static GameActionResult Success(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new(state, null);
    }

    public static GameActionResult Failure(GameState state, string error)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new(state, error);
    }

    public override string ToString() => IsSuccess ? "Действие выполнено." : $"Отказ: {Error}";
}
