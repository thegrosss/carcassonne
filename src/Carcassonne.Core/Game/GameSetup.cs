using Carcassonne.Core.Board;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

/// <summary>
/// Параметры новой партии: игроки в порядке хода, колода с заданным порядком плиток,
/// стартовая плитка и клетка, в которую она выкладывается при подготовке.
/// </summary>
/// <remarks>
/// Порядок плиток задаёт вызывающий код, поэтому начальное состояние воспроизводимо:
/// одна и та же настройка всегда даёт одну и ту же партию. Настройка неизменяема и делает
/// собственную копию игроков и плиток, так что изменения исходных коллекций на неё не влияют.
/// </remarks>
public sealed class GameSetup
{
    // Базовая игра рассчитана на 2–5 игроков (правила, п. 1).
    public const int MinPlayers = 2;
    public const int MaxPlayers = 5;

    // В демоверсии каждый игрок получает 5 фигурок вместо 7 (правила, п. 2).
    public const int DemoMeepleSupply = 5;

    // Демонстрационная партия состоит из 48 плиток: стартовая плитка и 47 плиток колоды (правила, п. 2).
    public const int DemoTileCount = 48;

    // Стартовая плитка выкладывается в центр стола (правила, п. 2).
    public static BoardPosition DefaultStartPosition { get; } = new(0, 0);

    /// <summary>
    /// Создаёт настройку партии.
    /// </summary>
    /// <param name="players">Игроки в порядке хода: первым ходит первый игрок списка.</param>
    /// <param name="drawPile">Плитки колоды в порядке вытягивания; стартовая плитка в неё не входит.</param>
    /// <param name="startTile">Стартовая плитка; по умолчанию — стандартная стартовая плитка базовой игры.</param>
    /// <param name="startPosition">Клетка для стартовой плитки; по умолчанию — центр поля.</param>
    public GameSetup(
        IEnumerable<Player> players,
        IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null,
        BoardPosition? startPosition = null)
    {
        Player[] orderedPlayers = ValidatePlayers(players);
        TileDefinition[] tiles = ValidateDrawPile(drawPile);

        Players = Array.AsReadOnly(orderedPlayers);
        DrawPile = Array.AsReadOnly(tiles);
        StartTile = startTile ?? SampleTiles.StartingTile;
        StartPosition = startPosition ?? DefaultStartPosition;
    }

    // Игроки в порядке хода.
    public IReadOnlyList<Player> Players { get; }

    // Плитки колоды в порядке вытягивания.
    public IReadOnlyList<TileDefinition> DrawPile { get; }

    public TileDefinition StartTile { get; }

    public BoardPosition StartPosition { get; }

    /// <summary>
    /// Настройка демоверсии: каждый игрок получает по 5 фигурок (правила, п. 2).
    /// </summary>
    public static GameSetup CreateDemo(
        IEnumerable<string> playerIds,
        IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null,
        BoardPosition? startPosition = null)
    {
        ArgumentNullException.ThrowIfNull(playerIds);

        var players = new List<Player>();
        foreach (string id in playerIds)
            players.Add(new Player(id, DemoMeepleSupply));

        return new GameSetup(players, drawPile, startTile, startPosition);
    }

    private static Player[] ValidatePlayers(IEnumerable<Player> players)
    {
        ArgumentNullException.ThrowIfNull(players);

        Player[] ordered = [.. players];
        if (ordered.Length is < MinPlayers or > MaxPlayers)
        {
            throw new ArgumentException(
                $"В партии должно быть от {MinPlayers} до {MaxPlayers} игроков, а передано {ordered.Length}.",
                nameof(players));
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Player player in ordered)
        {
            if (player is null)
                throw new ArgumentException("Список игроков не может содержать пустые элементы.", nameof(players));

            if (!ids.Add(player.Id))
                throw new ArgumentException($"Игрок '{player.Id}' указан несколько раз.", nameof(players));
        }

        return ordered;
    }

    private static TileDefinition[] ValidateDrawPile(IEnumerable<TileDefinition> drawPile)
    {
        ArgumentNullException.ThrowIfNull(drawPile);

        TileDefinition[] tiles = [.. drawPile];
        foreach (TileDefinition tile in tiles)
        {
            if (tile is null)
                throw new ArgumentException("Колода не может содержать пустые плитки.", nameof(drawPile));
        }

        return tiles;
    }

    public override string ToString() =>
        $"Настройка партии: игроков {Players.Count}, плиток в колоде {DrawPile.Count}, старт ({StartPosition.X}, {StartPosition.Y})";
}
