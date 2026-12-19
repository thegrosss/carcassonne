using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

public sealed class TileDeck(IEnumerable<TileDefinition> tiles)
{
    private readonly List<TileDefinition> _remaining = [.. tiles];

    public IReadOnlyList<TileDefinition> Remaining => _remaining;
    public int Count => _remaining.Count;
    public bool IsEmpty => Count == 0;

    public TileDefinition Peek() => _remaining[0];

    public TileDefinition Draw()
    {
        var tile = Peek();
        _remaining.RemoveAt(0);
        return tile;
    }

    public static TileDeck Shuffled(IEnumerable<TileDefinition> tiles, int seed)
    {
        TileDefinition[] shuffled = [.. tiles];
        new Random(seed).Shuffle(shuffled);
        return new TileDeck(shuffled);
    }
}
