using Carcassonne.Core.Board;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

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

    public GameSetup(
        IEnumerable<Player> players,
        IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null,
        BoardPosition? startPosition = null)
    {
        Players = Array.AsReadOnly(ValidatePlayers(players));
        DrawPile = TileDeck.CopyAndValidate(drawPile, nameof(drawPile)).AsReadOnly();
        StartTile = startTile ?? SampleTiles.StartingTile;
        StartPosition = startPosition ?? DefaultStartPosition;
    }

    // Игроки в порядке хода.
    public IReadOnlyList<Player> Players { get; }

    // Плитки колоды в порядке вытягивания.
    public IReadOnlyList<TileDefinition> DrawPile { get; }
    public TileDefinition StartTile { get; }
    public BoardPosition StartPosition { get; }

    public static GameSetup CreateDemo(
        IEnumerable<string> playerIds,
        IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null,
        BoardPosition? startPosition = null)
    {
        ArgumentNullException.ThrowIfNull(playerIds);

        var players = playerIds.Select(id => new Player(id, DemoMeepleSupply));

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

    public override string ToString() =>
        $"Настройка партии: игроков {Players.Count}, плиток в колоде {DrawPile.Count}, старт ({StartPosition.X}, {StartPosition.Y})";
}
