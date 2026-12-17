using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Game;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Application.Game;

/// <summary>
/// Партия глазами интерфейса: каждое действие возвращает обновлённое состояние или причину отказа,
/// а поиск допустимых ходов выполняется в фоне по снимку партии, чтобы интерфейс не подвисал.
/// </summary>
/// <remarks>
/// Действия проверяют правила на снимке партии и меняют состояние только после успешной проверки,
/// поэтому отказ не трогает ни поле, ни колоду, ни очередь, ни счёт. Готовые проверки берутся
/// из ядра: <see cref="TilePlacementValidator"/> для размещения плиток и
/// <see cref="MeeplePlacementValidator"/> для установки фигурок. Фоновые поиски получают
/// собственную копию состояния, поэтому одновременные изменения партии им не мешают.
/// </remarks>
public sealed class GameSession
{
    public GameSession(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        State = state;
    }

    /// <summary>Начинает новую партию по настройке.</summary>
    public GameSession(GameSetup setup)
        : this(GameState.Start(setup))
    {
    }

    public GameState State { get; }

    /// <summary>Неизменяемый снимок текущего состояния партии для фоновых поисков.</summary>
    public GameSnapshot Snapshot() => State.CaptureSnapshot();

    /// <summary>
    /// Первое действие хода. Возвращает обновлённое состояние либо причину отказа: не тот этап,
    /// пустая колода, неверный поворот или нарушение правил размещения.
    /// </summary>
    public GameActionResult PlaceTile(TilePlacement placement)
    {
        GameSnapshot snapshot = Snapshot();

        if (snapshot.Phase != TurnPhase.PlaceTile)
        {
            return Refuse(
                $"Сейчас нельзя выкладывать плитку: идёт этап «{TurnPhaseDescription.Describe(snapshot.Phase)}».");
        }

        if (snapshot.CurrentTile is null)
            return Refuse("В колоде не осталось плиток — выкладывать нечего.");

        if (placement.RotationDegrees % 90 != 0)
            return Refuse("Поворот плитки задаётся углом, кратным 90 градусам.");

        // Готовые правила размещения (задача 1.4) проверяются до изменения партии.
        TilePlacementResult validation = snapshot.ValidatePlacement(placement);
        if (!validation.IsAllowed)
            return Refuse(validation.Message ?? "Так плитку выложить нельзя.");

        State.PlaceTile(placement);
        return GameActionResult.Success(State);
    }

    /// <summary>
    /// Убирает вытянутую плитку, которой некуда лечь, и берёт следующую: по правилам такую плитку
    /// откладывают, а ход продолжается с новой плиткой. Возвращает обновлённое состояние либо
    /// причину отказа: не тот этап, пустая колода или у плитки есть куда лечь.
    /// </summary>
    public GameActionResult DiscardTile()
    {
        GameSnapshot snapshot = Snapshot();

        if (snapshot.Phase != TurnPhase.PlaceTile)
        {
            return Refuse(
                $"Сейчас нельзя сбросить плитку: идёт этап «{TurnPhaseDescription.Describe(snapshot.Phase)}».");
        }

        if (snapshot.CurrentTile is null)
            return Refuse("В колоде не осталось плиток — сбрасывать нечего.");

        if (snapshot.FindLegalPlacements().Count > 0)
            return Refuse("Эту плитку есть куда выложить — сбрасывать её нельзя.");

        State.DiscardTile();
        return State.CurrentPhase == TurnPhase.Finished
            ? GameActionResult.Success(State, State.LastScoringResults)
            : GameActionResult.Success(State);
    }

    /// <summary>
    /// Второе действие хода. Возвращает обновлённое состояние либо причину отказа: не тот этап,
    /// неизвестный участок, занятый объект или отсутствие свободных фигурок.
    /// </summary>
    public GameActionResult PlaceMeeple(FeatureSegmentRef segment)
    {
        GameSnapshot snapshot = Snapshot();

        if (snapshot.Phase != TurnPhase.PlaceMeeple)
        {
            return Refuse(
                $"Сейчас нельзя ставить фигурку: идёт этап «{TurnPhaseDescription.Describe(snapshot.Phase)}».");
        }

        if (snapshot.PlacedTilePosition is not { } placedTile)
            return Refuse("Сначала нужно выложить плитку.");

        // Готовые правила установки фигурки (задача 2.2) проверяются до изменения партии.
        BoardFeatureGraph graph = snapshot.BuildFeatureGraph();
        if (!graph.Contains(segment))
        {
            return Refuse(
                $"На клетке ({segment.Position.X}, {segment.Position.Y}) нет участка '{segment.FeatureId}'.");
        }

        MeeplePlacementResult validation =
            MeeplePlacementValidator.Validate(graph, snapshot.CurrentPlayer, snapshot.Meeples, placedTile, segment);
        if (!validation.IsAllowed)
            return Refuse(validation.Message ?? "Здесь нельзя поставить фигурку.");

        State.PlaceMeeple(segment);
        return GameActionResult.Success(State);
    }

    /// <summary>Пропускает установку фигурки: по правилам игрок не обязан её выставлять.</summary>
    public GameActionResult SkipMeeple()
    {
        if (State.CurrentPhase != TurnPhase.PlaceMeeple)
        {
            return Refuse(
                $"Сейчас нельзя пропустить фигурку: идёт этап «{TurnPhaseDescription.Describe(State.CurrentPhase)}».");
        }

        State.SkipMeeple();
        return GameActionResult.Success(State);
    }

    /// <summary>
    /// Завершает ход, когда действия хода выполнены: подсчитывает очки за завершённые объекты,
    /// обновляет счёт, возвращает фигурки владельцам и передаёт ход следующему игроку.
    /// Итоги начисления возвращаются интерфейсу вместе с состоянием.
    /// </summary>
    public GameActionResult PassTurn()
    {
        if (State.CurrentPhase != TurnPhase.PassTurn)
        {
            return Refuse(
                $"Сейчас нельзя передать ход: идёт этап «{TurnPhaseDescription.Describe(State.CurrentPhase)}».");
        }

        State.PassTurn();
        return GameActionResult.Success(State, State.LastScoringResults);
    }

    /// <summary>
    /// Ищет допустимые размещения плитки текущего хода в фоновом потоке по снимку партии.
    /// Если выкладывать нечего, возвращается пустой список.
    /// </summary>
    public Task<IReadOnlyList<TilePlacement>> FindLegalPlacementsAsync(CancellationToken cancellationToken = default)
    {
        // Снимок берётся сразу, поэтому результат описывает партию на момент вызова.
        GameSnapshot snapshot = Snapshot();

        if (snapshot.Phase != TurnPhase.PlaceTile || snapshot.CurrentTile is null)
            return Task.FromResult<IReadOnlyList<TilePlacement>>([]);

        return Task.Run(snapshot.FindLegalPlacements, cancellationToken);
    }

    /// <summary>
    /// Ищет участки выложенной плитки, доступные текущему игроку для фигурки, в фоновом потоке
    /// по снимку партии. Если плитка ещё не выложена, возвращается пустой список.
    /// </summary>
    public Task<IReadOnlyList<FeatureSegmentRef>> FindAvailableMeeplePlacementsAsync(
        CancellationToken cancellationToken = default)
    {
        GameSnapshot snapshot = Snapshot();

        if (snapshot.Phase != TurnPhase.PlaceMeeple || snapshot.PlacedTilePosition is null)
            return Task.FromResult<IReadOnlyList<FeatureSegmentRef>>([]);

        return Task.Run(snapshot.FindAvailableMeeplePlacements, cancellationToken);
    }

    private GameActionResult Refuse(string error)
    {
        if (State.CurrentPhase == TurnPhase.Finished)
            error = "Партия завершена. В колоде не осталось плиток.";

        return GameActionResult.Failure(State, error);
    }
}
