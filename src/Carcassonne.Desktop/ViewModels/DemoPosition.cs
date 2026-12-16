using Carcassonne.Application.Game;
using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Desktop.ViewModels;

// Демонстрационная партия для экрана игры.
public static class DemoPosition
{
    public static GameSession CreateSession(IEnumerable<string> playerIds) =>
        new(GameSetup.CreateDemo(playerIds, DemoDeck()));

    public static GameSession CreateShuffledSession(IEnumerable<string> playerIds)
    {
        var deck = TileDeck.Shuffled(DemoDeck(), Random.Shared.Next());
        return new GameSession(GameSetup.CreateDemo(playerIds, deck.Remaining));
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
        int count = GameSetup.DemoTileCount - 1;
        var deck = new List<TileDefinition>(count);
        while (deck.Count < count)
            deck.Add(kinds[deck.Count % kinds.Length]);

        return deck.AsReadOnly();
    }
}
