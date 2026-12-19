using Carcassonne.Core.Board;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

public sealed class GameSetup
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 5;
    public const int DemoMeepleSupply = 5;
    public const int DemoTileCount = 48;
    public static BoardPosition DefaultStartPosition { get; } = new(0, 0);

    public GameSetup(IEnumerable<Player> players, IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null, BoardPosition? startPosition = null)
    {
        Players = [.. players];
        DrawPile = [.. drawPile];
        StartTile = startTile ?? SampleTiles.StartingTile;
        StartPosition = startPosition ?? DefaultStartPosition;

        if (Players.Count is < MinPlayers or > MaxPlayers)
            throw new ArgumentException($"В партии должно быть от {MinPlayers} до {MaxPlayers} игроков.");
        if (Players.Any(player => player is null) || Players.Select(player => player.Id).Distinct().Count() != Players.Count)
            throw new ArgumentException("Неверный список игроков.");
        if (DrawPile.Any(tile => tile is null))
            throw new ArgumentException("В колоде есть пустая плитка.");
    }

    public IReadOnlyList<Player> Players { get; }
    public IReadOnlyList<TileDefinition> DrawPile { get; }
    public TileDefinition StartTile { get; }
    public BoardPosition StartPosition { get; }

    public static GameSetup CreateDemo(IEnumerable<string> playerIds, bool shuffle = false)
    {
        TileDefinition[] deck = [.. DemoDeck()];
        if (shuffle)
            Random.Shared.Shuffle(deck);
        return CreateDemo(playerIds, deck);
    }

    public static IReadOnlyList<TileDefinition> DemoDeck()
    {
        TileDefinition[] kinds =
        [
            SampleTiles.StraightRoad,
            SampleTiles.CurvedRoad,
            SampleTiles.RoadEnd,
            SampleTiles.Crossroads,
            SampleTiles.CityEnd,
            SampleTiles.CityEndWithPennant,
            SampleTiles.CityAcross,
            SampleTiles.SplitCities,
            SampleTiles.RoadEndAtCity,
            SampleTiles.Monastery,
            SampleTiles.MonasteryWithRoad
        ];

        // 48 плиток: стартовая плюс 47 в колоде.
        return [.. Enumerable.Range(0, GameSetup.DemoTileCount - 1).Select(index => kinds[index % kinds.Length])];
    }

    public static GameSetup CreateDemo(IEnumerable<string> playerIds, IEnumerable<TileDefinition> drawPile,
        TileDefinition? startTile = null, BoardPosition? startPosition = null) =>
        new(playerIds.Select(id => new Player(id, DemoMeepleSupply)), drawPile, startTile, startPosition);
}
