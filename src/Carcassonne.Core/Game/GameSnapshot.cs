using System.Collections.ObjectModel;
using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

/// <summary>
/// Неизменяемый снимок партии: поле, порядок оставшихся плиток, игроки, текущий этап, плитка
/// этого хода, выложенные фигурки и счёт. Снимок не зависит от дальнейших изменений партии,
/// поэтому по нему можно безопасно искать ходы в фоновом потоке.
/// </summary>
/// <remarks>
/// Изменяемые данные (поле, колода, фигурки, счёт) снимок копирует, а игроков и описания плиток
/// разделяет с партией: они неизменяемы. Проверки на снимке — это те же готовые правила, что и
/// в партии: <see cref="TilePlacementValidator"/> для размещения плиток и
/// <see cref="MeeplePlacementValidator"/> для установки фигурок.
/// </remarks>
public sealed class GameSnapshot
{
    private readonly TileDefinition[] drawPile;

    internal GameSnapshot(
        IReadOnlyDictionary<BoardPosition, TileDefinition> board,
        TileDefinition[] drawPile,
        IReadOnlyList<Player> players,
        int currentPlayerIndex,
        TurnPhase phase,
        BoardPosition? placedTilePosition,
        IReadOnlyList<MeeplePlacement> meeples,
        IReadOnlyDictionary<string, int> scores,
        TileDefinition startTile,
        BoardPosition startPosition)
    {
        Board = board;
        this.drawPile = drawPile;
        DrawPile = Array.AsReadOnly(drawPile);
        Players = players;
        CurrentPlayerIndex = currentPlayerIndex;
        Phase = phase;
        PlacedTilePosition = placedTilePosition;
        Meeples = meeples;
        Scores = scores;
        StartTile = startTile;
        StartPosition = startPosition;
    }

    // Поле снимка: клетка → плитка.
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board { get; }

    // Стартовая плитка и клетка, в которую она выложена при подготовке партии.
    public TileDefinition StartTile { get; }

    public BoardPosition StartPosition { get; }

    // Оставшиеся плитки колоды в порядке вытягивания.
    public IReadOnlyList<TileDefinition> DrawPile { get; }

    // Игроки в порядке хода.
    public IReadOnlyList<Player> Players { get; }

    public int CurrentPlayerIndex { get; }

    public Player CurrentPlayer => Players[CurrentPlayerIndex];

    public TurnPhase Phase { get; }

    // Клетка плитки, выложенной в этом ходу; null, если плитка ещё не выложена.
    public BoardPosition? PlacedTilePosition { get; }

    public IReadOnlyList<MeeplePlacement> Meeples { get; }

    public IReadOnlyDictionary<string, int> Scores { get; }

    public IReadOnlyList<string> Winners
    {
        get
        {
            if (Phase != TurnPhase.Finished)
                return [];

            int bestScore = Scores.Values.Max();
            return Players.Where(player => Scores[player.Id] == bestScore).Select(player => player.Id).ToArray();
        }
    }

    public int PlacedTileCount => Board.Count;

    // Плитка, которую должен выложить текущий игрок; null, если выкладывать нечего.
    public TileDefinition? CurrentTile =>
        Phase == TurnPhase.PlaceTile && drawPile.Length > 0 ? drawPile[0] : null;

    // Граф связности участков по полю снимка.
    public BoardFeatureGraph BuildFeatureGraph() => BoardFeatureGraph.Build(Board);

    /// <summary>
    /// Проверяет размещение плитки этого хода готовыми правилами размещения (задача 1.4).
    /// </summary>
    /// <exception cref="InvalidOperationException">В снимке нет плитки для выкладывания.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Поворот не кратен 90 градусам.</exception>
    public TilePlacementResult ValidatePlacement(TilePlacement placement)
    {
        TileDefinition tile = CurrentTile ??
            throw new InvalidOperationException("В снимке нет плитки для выкладывания.");

        return TilePlacementValidator.Validate(
            Board,
            placement.Position,
            TileRotation.Rotate(tile, placement.RotationDegrees));
    }

    /// <summary>
    /// Ищет все допустимые размещения плитки этого хода готовыми правилами (задача 1.5).
    /// Без плитки возвращается пустой список.
    /// </summary>
    public IReadOnlyList<TilePlacement> FindLegalPlacements() =>
        CurrentTile is { } tile ? TilePlacementValidator.FindLegalPlacements(Board, tile) : [];

    /// <summary>
    /// Ищет участки выложенной в этом ходу плитки, на которые текущий игрок может поставить
    /// фигурку, готовыми правилами установки (задача 2.2). Вне этапа установки фигурки
    /// и до выкладывания плитки возвращается пустой список.
    /// </summary>
    public IReadOnlyList<FeatureSegmentRef> FindAvailableMeeplePlacements()
    {
        if (Phase != TurnPhase.PlaceMeeple ||
            PlacedTilePosition is not { } placedTile ||
            !Board.TryGetValue(placedTile, out TileDefinition? tile))
        {
            return [];
        }

        BoardFeatureGraph graph = BuildFeatureGraph();
        var segments = new List<FeatureSegmentRef>();

        foreach (TileFeature feature in tile.Features)
        {
            var segment = new FeatureSegmentRef(placedTile, feature.Id);
            if (MeeplePlacementValidator.Validate(graph, CurrentPlayer, Meeples, placedTile, segment).IsAllowed)
                segments.Add(segment);
        }

        return segments.AsReadOnly();
    }

    public override string ToString()
    {
        string deck = drawPile.Length > 0 ? drawPile[0].Id : "пусто";
        return $"Снимок: игроков {Players.Count}, плиток на поле {Board.Count}, " +
            $"в колоде {drawPile.Length} (следующая '{deck}'), этап «{TurnPhaseDescription.Describe(Phase)}»";
    }
}
