using System.Collections.ObjectModel;
using Carcassonne.Core.Board;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

/// <summary>
/// Начальное состояние партии: игроки в порядке хода, поле со стартовой плиткой,
/// колода с заданным порядком плиток, пустой список фигурок и нулевой счёт игроков.
/// </summary>
/// <remarks>
/// Состояние создаётся по настройке <see cref="GameSetup"/> методом <see cref="Start"/>.
/// Порядок плиток в колоде задаётся настройкой, поэтому начальное состояние воспроизводимо.
/// Поле представлено словарём «клетка → плитка» и напрямую принимается уже готовыми проверками
/// размещения (<see cref="TilePlacementValidator"/>) и графом связности участков.
/// </remarks>
public sealed class GameState
{
    private readonly Dictionary<BoardPosition, TileDefinition> board;
    private readonly Dictionary<string, int> scores;

    private GameState(Player[] players, TileDefinition startTile, BoardPosition startPosition, TileDeck deck)
    {
        Players = Array.AsReadOnly(players);
        StartTile = startTile;
        StartPosition = startPosition;
        Deck = deck;

        // Стартовая плитка кладётся на поле до начала партии (правила, п. 2).
        board = new Dictionary<BoardPosition, TileDefinition> { [startPosition] = startTile };
        Board = new ReadOnlyDictionary<BoardPosition, TileDefinition>(board);

        // Ни один игрок ещё не выставил фигурку, у всех ноль очков.
        List<MeeplePlacement> meeples = [];
        Meeples = meeples.AsReadOnly();

        scores = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Player player in players)
            scores[player.Id] = 0;

        Scores = new ReadOnlyDictionary<string, int>(scores);
    }

    /// <summary>
    /// Начинает партию: стартовая плитка выкладывается на поле, остальные плитки уходят в колоду.
    /// </summary>
    public static GameState Start(GameSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        Player[] orderedPlayers = [.. setup.Players];

        return new GameState(
            orderedPlayers,
            setup.StartTile,
            setup.StartPosition,
            TileDeck.FromOrder(setup.DrawPile));
    }

    // Игроки в порядке хода: первым ходит Players[0].
    public IReadOnlyList<Player> Players { get; }

    // Номер игрока, чей ход наступил. В начальном состоянии ход у первого игрока.
    public int CurrentPlayerIndex { get; }

    public Player CurrentPlayer => Players[CurrentPlayerIndex];

    // Стартовая плитка и клетка, в которую она выложена при подготовке партии.
    public TileDefinition StartTile { get; }

    public BoardPosition StartPosition { get; }

    // Поле: клетка → плитка. В начальном состоянии на поле только стартовая плитка.
    public IReadOnlyDictionary<BoardPosition, TileDefinition> Board { get; }

    // Колода с заданным порядком плиток; стартовая плитка в неё не входит.
    public TileDeck Deck { get; }

    // Сколько плиток уже выложено на поле.
    public int PlacedTileCount => board.Count;

    // Фигурки на поле. В начальном состоянии их нет.
    public IReadOnlyList<MeeplePlacement> Meeples { get; }

    // Очки игроков: идентификатор игрока → накопленные очки.
    public IReadOnlyDictionary<string, int> Scores { get; }

    public int GetScore(string playerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(playerId);

        return scores.TryGetValue(playerId, out int points)
            ? points
            : throw new KeyNotFoundException($"В партии нет игрока '{playerId}'.");
    }

    public override string ToString() =>
        $"Партия: игроков {Players.Count}, плиток на поле {board.Count}, в колоде {Deck.Count}";
}
