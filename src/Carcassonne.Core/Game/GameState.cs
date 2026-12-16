using System.Collections.ObjectModel;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Scoring;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

/// <summary>
/// Состояние партии: игроки в порядке хода, поле со стартовой и выложенными плитками,
/// колода с заданным порядком плиток, текущий этап хода, фигурки на поле и счёт игроков.
/// </summary>
/// <remarks>
/// Партия начинается методом <see cref="Start"/> по настройке <see cref="GameSetup"/>.
/// Ход проходит три этапа (правила, п. 3): <see cref="TurnPhase.PlaceTile"/> — игрок выкладывает
/// плитку, <see cref="TurnPhase.PlaceMeeple"/> — ставит фигурку или пропускает установку,
/// <see cref="TurnPhase.PassTurn"/> — ход передаётся следующему игроку по часовой стрелке.
/// Нарушения правил размещения и установки фигурок возвращаются как результаты проверок,
/// а вызов действия не на своём этапе — ошибка вызывающего кода, поэтому методы этапов бросают
/// <see cref="InvalidOperationException"/>.
/// </remarks>
public sealed class GameState
{
    private readonly Dictionary<BoardPosition, TileDefinition> board;
    private readonly Dictionary<string, int> scores;
    private readonly List<MeeplePlacement> meeples;
    private readonly List<GameMove> moves = [];
    private int currentPlayerIndex;
    private TurnPhase currentPhase = TurnPhase.PlaceTile;
    private BoardPosition? placedTilePosition;

    private GameState(GameSetup setup)
    {
        Setup = setup;
        Moves = moves.AsReadOnly();
        Players = setup.Players;
        StartTile = setup.StartTile;
        StartPosition = setup.StartPosition;
        Deck = TileDeck.FromOrder(setup.DrawPile);
        if (Deck.IsEmpty)
            currentPhase = TurnPhase.Finished;

        // Стартовая плитка кладётся на поле до начала партии (правила, п. 2).
        board = new Dictionary<BoardPosition, TileDefinition> { [StartPosition] = StartTile };
        Board = new ReadOnlyDictionary<BoardPosition, TileDefinition>(board);

        // Ни один игрок ещё не выставил фигурку, у всех ноль очков.
        meeples = [];
        Meeples = meeples.AsReadOnly();

        scores = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Player player in Players)
            scores[player.Id] = 0;

        Scores = new ReadOnlyDictionary<string, int>(scores);
    }

    /// <summary>
    /// Начинает партию: стартовая плитка выкладывается на поле, остальные плитки уходят в колоду.
    /// Первый ход достаётся первому игроку и начинается с этапа <see cref="TurnPhase.PlaceTile"/>.
    /// </summary>
    public static GameState Start(GameSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        return new GameState(setup);
    }

    public GameSetup Setup { get; }
    public IReadOnlyList<GameMove> Moves { get; }

    // Игроки в порядке хода: первым ходит Players[0].
    public IReadOnlyList<Player> Players { get; }

    // Номер игрока, чей ход идёт сейчас.
    public int CurrentPlayerIndex => currentPlayerIndex;

    public Player CurrentPlayer => Players[CurrentPlayerIndex];

    // Этап, который должен выполнить текущий игрок.
    public TurnPhase CurrentPhase => currentPhase;

    // Плитка, которую обязан выложить текущий игрок на этапе PlaceTile.
    // На других этапах и при пустой колоде равна null.
    public TileDefinition? CurrentTile =>
        currentPhase == TurnPhase.PlaceTile && Deck.TryPeek(out TileDefinition? tile) ? tile : null;

    // Клетка плитки, выложенной в этом ходу; null, пока плитка не выложена и после передачи хода.
    public BoardPosition? PlacedTilePosition => placedTilePosition;

    // Стартовая плитка и клетка, в которую она выложена при подготовке партии.
    public TileDefinition StartTile { get; }

    public BoardPosition StartPosition { get; }

    // Поле: клетка → плитка. В начальном состоянии на поле только стартовая плитка.
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board { get; }

    // Колода с заданным порядком плиток; стартовая плитка в неё не входит.
    public TileDeck Deck { get; }

    // Сколько плиток уже выложено на поле.
    public int PlacedTileCount => board.Count;

    // Фигурки на поле: поставленные игроками и ещё не возвращённые после подсчёта очков.
    public IReadOnlyList<MeeplePlacement> Meeples { get; }

    // Очки игроков: идентификатор игрока → накопленные очки.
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

    /// <summary>
    /// Первое действие хода: выкладывает верхнюю плитку колоды в указанную клетку с указанным
    /// поворотом. Успешное выкладывание забирает плитку из колоды и переводит ход на этап
    /// <see cref="TurnPhase.PlaceMeeple"/>; при нарушении правил размещения состояние не меняется.
    /// </summary>
    /// <exception cref="InvalidOperationException">Сейчас не этап выкладывания плитки или колода пуста.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Поворот не кратен 90 градусам.</exception>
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
        placedTilePosition = placement.Position;
        currentPhase = TurnPhase.PlaceMeeple;
        moves.Add(new GameMove(MoveKind.PlaceTile, placement));

        return result;
    }

    /// <summary>
    /// Убирает вытянутую плитку, которой некуда лечь, и берёт следующую: по правилам такую плитку
    /// откладывают в коробку и тянут другую. Сброс последней плитки завершает партию.
    /// </summary>
    /// <exception cref="InvalidOperationException">Сейчас не этап выкладывания плитки, колода пуста
    /// или вытянутую плитку есть куда выложить.</exception>
    public void DiscardTile()
    {
        EnsurePhase(TurnPhase.PlaceTile, "сбросить плитку");

        TileDefinition tile = CurrentTile ??
            throw new InvalidOperationException("В колоде не осталось плиток — сбрасывать нечего.");

        // Сбрасывать можно только ту плитку, которой действительно некуда лечь.
        if (TilePlacementValidator.FindLegalPlacements(Board, tile).Count > 0)
            throw new InvalidOperationException("Эту плитку есть куда выложить — сбрасывать её нельзя.");

        Deck.Draw();
        if (Deck.IsEmpty)
            FinishGame([]);
        moves.Add(new GameMove(MoveKind.DiscardTile));
    }

    /// <summary>
    /// Второе действие хода: ставит фигурку текущего игрока на участок выложенной в этом ходу
    /// плитки. Успешная установка переводит ход на этап <see cref="TurnPhase.PassTurn"/>.
    /// Если участок занят, плитка не эта — состояние не меняется и возвращается причина отказа.
    /// </summary>
    /// <exception cref="InvalidOperationException">Сейчас не этап установки фигурки.</exception>
    /// <exception cref="ArgumentException">Указанного участка нет на поле.</exception>
    public MeeplePlacementResult PlaceMeeple(FeatureSegmentRef segment)
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "поставить фигурку");

        BoardPosition placedTile = placedTilePosition ??
            throw new InvalidOperationException("Плитка этого хода ещё не выложена.");

        BoardFeatureGraph graph = BoardFeatureGraph.Build(Board);
        MeeplePlacementResult result =
            MeeplePlacementValidator.Validate(graph, CurrentPlayer, Meeples, placedTile, segment);
        if (!result.IsAllowed)
            return result;

        meeples.Add(new MeeplePlacement(CurrentPlayer.Id, segment));
        currentPhase = TurnPhase.PassTurn;
        moves.Add(new GameMove(MoveKind.PlaceMeeple, FeatureId: segment.FeatureId));

        return result;
    }

    /// <summary>
    /// Пропускает установку фигурки и переводит ход на этап <see cref="TurnPhase.PassTurn"/>:
    /// по правилам игрок не обязан выставлять фигурку каждый ход.
    /// </summary>
    /// <exception cref="InvalidOperationException">Сейчас не этап установки фигурки.</exception>
    public void SkipMeeple()
    {
        EnsurePhase(TurnPhase.PlaceMeeple, "пропустить установку фигурки");
        currentPhase = TurnPhase.PassTurn;
        moves.Add(new GameMove(MoveKind.SkipMeeple));
    }

    /// <summary>
    /// Завершает ход: подсчитывает очки за объекты, завершённые плиткой этого хода, обновляет счёт,
    /// возвращает фигурки из завершённых объектов владельцам (правила, п. 3–5), затем передаёт ход
    /// следующему игроку по часовой стрелке и начинает его с этапа <see cref="TurnPhase.PlaceTile"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Действия текущего хода ещё не выполнены.</exception>
    public void PassTurn()
    {
        EnsurePhase(TurnPhase.PassTurn, "передать ход");

        var completed = ScoreCompletedFeatures();
        placedTilePosition = null;
        if (Deck.IsEmpty)
        {
            FinishGame(completed);
        }
        else
        {
            LastScoringResults = completed;
            currentPlayerIndex = (currentPlayerIndex + 1) % Players.Count;
            currentPhase = TurnPhase.PlaceTile;
        }
        moves.Add(new GameMove(MoveKind.PassTurn));
    }

    private void FinishGame(IReadOnlyList<FeatureScoreResult> completed)
    {
        var graph = BoardFeatureGraph.Build(Board);
        var finalScores = FinalScoring.Collect(graph, Meeples);
        foreach (var result in finalScores)
            ApplyScoring(result);

        meeples.RemoveAll(meeple => graph.GetGroup(meeple.Segment).Type != TileFeatureType.Field);
        LastScoringResults = [.. completed, .. finalScores];
        currentPhase = TurnPhase.Finished;
    }

    // Очки за объекты, завершённые плиткой этого хода: счёт обновляется, фигурки возвращаются.
    private IReadOnlyList<FeatureScoreResult> ScoreCompletedFeatures()
    {
        if (placedTilePosition is not { } placedTile)
            return [];

        BoardFeatureGraph graph = BoardFeatureGraph.Build(Board);
        IReadOnlyList<FeatureScoreResult> results =
            TurnScoring.CollectCompletedFeatures(graph, placedTile, Meeples);

        foreach (FeatureScoreResult result in results)
            ApplyScoring(result);

        return results;
    }

    // Применяет результат подсчёта: очки получают указанные игроки, их фигурки возвращаются в запас.
    private void ApplyScoring(FeatureScoreResult result)
    {
        foreach (PlayerScore scorer in result.Scorers)
            scores[scorer.PlayerId] += scorer.Points;

        foreach (MeeplePlacement meeple in result.MeeplesToReturn)
            meeples.Remove(meeple);
    }

    private void EnsurePhase(TurnPhase expected, string action)
    {
        if (currentPhase == expected)
            return;

        throw new InvalidOperationException(
            $"Нельзя {action}: сейчас этап «{TurnPhaseDescription.Describe(currentPhase)}», " +
            $"а нужен «{TurnPhaseDescription.Describe(expected)}».");
    }

    /// <summary>
    /// Делает неизменяемый снимок партии. Снимок копирует изменяемые данные, поэтому дальнейшие
    /// изменения партии на него не влияют: по нему можно искать ходы в фоновом потоке.
    /// </summary>
    public GameSnapshot CaptureSnapshot() => new(
        new ReadOnlyDictionary<BoardPosition, TileDefinition>(
            new Dictionary<BoardPosition, TileDefinition>(board)),
        [.. Deck.Remaining],
        Players,
        currentPlayerIndex,
        currentPhase,
        placedTilePosition,
        Array.AsReadOnly(meeples.ToArray()),
        new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(scores, StringComparer.Ordinal)),
        StartTile,
        StartPosition);

    public override string ToString() =>
        $"Партия: игроков {Players.Count}, плиток на поле {board.Count}, в колоде {Deck.Count}, " +
        $"ход '{CurrentPlayer.Id}', этап «{TurnPhaseDescription.Describe(currentPhase)}»";
}
