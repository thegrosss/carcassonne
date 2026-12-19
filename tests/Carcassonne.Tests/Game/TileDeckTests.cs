using Carcassonne.Core.Game;
using Carcassonne.Core.Tiles;
using static Carcassonne.Tests.Game.TestTurns;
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

    [Fact]
    public void FromOrderKeepsTheGivenDrawOrder()
    {
        TileDeck deck = TileDeck.FromOrder(OrderedTiles);

        var drawn = DrawAll(deck);
        Assert.Equal(OrderedTiles.Select(tile => tile.Id), drawn);
        Assert.Equal(drawn, DrawAll(TileDeck.FromOrder(OrderedTiles)));
        Assert.Equal(0, deck.Count);
        Assert.True(deck.IsEmpty);
    }

    [Fact]
    public void PeekingKeepsTheFirstTileAndDrawingRemovesIt()
    {
        TileDeck deck = TileDeck.FromOrder(OrderedTiles);

        Assert.Same(SampleTiles.RoadEnd, deck.Peek());
        Assert.True(deck.TryPeek(out TileDefinition? peeked));
        Assert.Same(SampleTiles.RoadEnd, peeked);
        Assert.Equal(OrderedTiles.Length, deck.Count);
        Assert.Same(peeked, deck.Draw());
        Assert.Equal(OrderedTiles.Length - 1, deck.Count);
        Assert.Same(SampleTiles.StraightRoad, deck.Peek());
        Assert.DoesNotContain(SampleTiles.RoadEnd, deck.Remaining);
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
    public void OrderedDeckRejectsMissingTiles()
    {
        Assert.Throws<ArgumentNullException>(() => TileDeck.FromOrder(null!));
        Assert.Throws<ArgumentException>(() => TileDeck.FromOrder([SampleTiles.RoadEnd, null!]));
    }

    [Theory]
    [InlineData(12345)]
    [InlineData(7)]
    public void ShufflingIsReproducibleAndKeepsEveryTile(int seed)
    {
        TileDeck first = TileDeck.Shuffled(OrderedTiles, seed);
        TileDeck second = TileDeck.Shuffled(OrderedTiles, seed);

        var order = DrawAll(first);
        var original = OrderedTiles.Select(tile => tile.Id).ToArray();
        Assert.Equal(order, DrawAll(second));
        Assert.NotEqual(original, order);
        Assert.Equal(original.Order(), order.Order());
    }

    [Fact]
    public void ShuffledDeckRejectsMissingTiles()
    {
        Assert.Throws<ArgumentNullException>(() => TileDeck.Shuffled(null!, 1));
        Assert.Throws<ArgumentException>(() => TileDeck.Shuffled([null!], 1));
    }
}
