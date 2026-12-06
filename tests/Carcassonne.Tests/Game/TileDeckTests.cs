using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using Xunit;

namespace Carcassonne.Tests.Game;

// Задача 3.1: колода с заданным порядком плиток для воспроизводимых проверок.
public class TileDeckTests
{
    // Шесть разных плиток: по ним видно и порядок вытягивания, и состав колоды.
    private static readonly TileDefinition[] OrderedTiles =
    [
        SampleTiles.RoadEnd,
        SampleTiles.StraightRoad,
        SampleTiles.CurvedRoad,
        SampleTiles.Crossroads,
        SampleTiles.CityEnd,
        SampleTiles.Monastery
    ];

    private static string[] DrawAll(TileDeck deck)
    {
        var drawn = new List<string>();
        while (deck.TryDraw(out TileDefinition? tile))
            drawn.Add(tile.Id);

        return [.. drawn];
    }

    [Fact]
    public void FromOrderKeepsTheGivenDrawOrder()
    {
        TileDeck deck = TileDeck.FromOrder(OrderedTiles);

        Assert.Equal(OrderedTiles.Select(tile => tile.Id), DrawAll(deck));
        Assert.Equal(0, deck.Count);
        Assert.True(deck.IsEmpty);
    }

    [Fact]
    public void PeekShowsTheNextTileWithoutRemovingIt()
    {
        TileDeck deck = TileDeck.FromOrder(OrderedTiles);

        Assert.Same(SampleTiles.RoadEnd, deck.Peek());
        Assert.True(deck.TryPeek(out TileDefinition? peeked));
        Assert.Same(SampleTiles.RoadEnd, peeked);
        Assert.Equal(OrderedTiles.Length, deck.Count);
    }

    [Fact]
    public void DrawRemovesTheTileFromTheDeck()
    {
        TileDeck deck = TileDeck.FromOrder(OrderedTiles);

        Assert.Same(SampleTiles.RoadEnd, deck.Draw());
        Assert.Equal(OrderedTiles.Length - 1, deck.Count);
        Assert.Same(SampleTiles.StraightRoad, deck.Peek());
        Assert.DoesNotContain(deck.Remaining, tile => ReferenceEquals(tile, SampleTiles.RoadEnd));
    }

    [Fact]
    public void TwoDecksWithTheSameOrderAreDrawnIdentically()
    {
        TileDeck first = TileDeck.FromOrder(OrderedTiles);
        TileDeck second = TileDeck.FromOrder(OrderedTiles);

        Assert.Equal(DrawAll(first), DrawAll(second));
    }

    [Fact]
    public void DeckDoesNotDependOnLaterChangesToTheSourceSequence()
    {
        var source = new List<TileDefinition> { SampleTiles.RoadEnd, SampleTiles.StraightRoad };
        TileDeck deck = TileDeck.FromOrder(source);

        source.Clear();

        Assert.Equal(2, deck.Count);
        Assert.Same(SampleTiles.RoadEnd, deck.Peek());
    }

    [Fact]
    public void EmptyDeckReportsItselfAndRejectsDrawing()
    {
        TileDeck deck = TileDeck.FromOrder([]);

        Assert.Equal(0, deck.Count);
        Assert.True(deck.IsEmpty);
        Assert.Empty(deck.Remaining);
        Assert.False(deck.TryPeek(out _));
        Assert.False(deck.TryDraw(out _));
        Assert.Throws<InvalidOperationException>(() => deck.Peek());
        Assert.Throws<InvalidOperationException>(() => deck.Draw());
    }

    [Fact]
    public void FromOrderRejectsANullSequence()
    {
        Assert.Throws<ArgumentNullException>(() => TileDeck.FromOrder(null!));
    }

    [Fact]
    public void FromOrderRejectsANullTile()
    {
        Assert.Throws<ArgumentException>(() => TileDeck.FromOrder([SampleTiles.RoadEnd, null!]));
    }

    [Fact]
    public void ShuffledWithTheSameSeedIsReproducible()
    {
        TileDeck first = TileDeck.Shuffled(OrderedTiles, seed: 12345);
        TileDeck second = TileDeck.Shuffled(OrderedTiles, seed: 12345);

        Assert.Equal(DrawAll(first), DrawAll(second));
    }

    [Fact]
    public void ShuffledChangesTheOrderOfTheGivenSequence()
    {
        TileDeck deck = TileDeck.Shuffled(OrderedTiles, seed: 12345);

        Assert.NotEqual([.. OrderedTiles.Select(tile => tile.Id)], DrawAll(deck));
    }

    [Fact]
    public void ShuffledKeepsEveryTile()
    {
        TileDeck deck = TileDeck.Shuffled(OrderedTiles, seed: 7);

        string[] expected = [.. OrderedTiles.Select(tile => tile.Id).OrderBy(id => id, StringComparer.Ordinal)];
        string[] actual = [.. DrawAll(deck).OrderBy(id => id, StringComparer.Ordinal)];

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ShuffledRejectsANullSequence()
    {
        Assert.Throws<ArgumentNullException>(() => TileDeck.Shuffled(null!, 1));
    }

    [Fact]
    public void ShuffledRejectsANullTile()
    {
        Assert.Throws<ArgumentException>(() => TileDeck.Shuffled([null!], 1));
    }
}
