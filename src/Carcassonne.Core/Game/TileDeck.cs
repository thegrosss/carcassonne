using System.Diagnostics.CodeAnalysis;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Game;

/// <summary>
/// Колода плиток, из которой игроки вытягивают по одной плитке за ход.
/// Порядок вытягивания задаётся при создании колоды, поэтому партии и проверки,
/// построенные на одной и той же последовательности плиток, воспроизводимы.
/// </summary>
/// <remarks>
/// Колода изменяема: <see cref="Draw"/> забирает верхнюю плитку, и в колоду она уже не возвращается.
/// Пустая колода означает, что все плитки выложены. Стартовая плитка в колоду не входит:
/// она кладётся на поле при подготовке партии.
/// </remarks>
public sealed class TileDeck
{
    private readonly List<TileDefinition> tiles;

    private TileDeck(List<TileDefinition> tiles) => this.tiles = tiles;

    // Колода с заданным порядком: первой вытягивается первая плитка последовательности.
    public static TileDeck FromOrder(IEnumerable<TileDefinition> tiles) =>
        new(CopyAndValidate(tiles, nameof(tiles)));

    // Колода, перемешанная детерминированным генератором с указанным зерном:
    // одно и то же зерно даёт один и тот же порядок плиток.
    public static TileDeck Shuffled(IEnumerable<TileDefinition> tiles, int seed)
    {
        List<TileDefinition> shuffled = CopyAndValidate(tiles, nameof(tiles));
        var random = new Random(seed);

        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        return new TileDeck(shuffled);
    }

    // Сколько плиток ещё в колоде.
    public int Count => tiles.Count;

    public bool IsEmpty => tiles.Count == 0;

    // Оставшиеся плитки в порядке вытягивания. Представление живое: после Draw список короче.
    public IReadOnlyList<TileDefinition> Remaining => tiles.AsReadOnly();

    // Верхняя плитка колоды — та, которую вытянут следующей; из колоды не убирается.
    public TileDefinition Peek() => TryPeek(out TileDefinition? tile)
        ? tile
        : throw new InvalidOperationException("Колода пуста.");

    public bool TryPeek([NotNullWhen(true)] out TileDefinition? tile)
    {
        if (tiles.Count == 0)
        {
            tile = null;
            return false;
        }

        tile = tiles[0];
        return true;
    }

    // Вытягивает верхнюю плитку: она покидает колоду.
    public TileDefinition Draw() => TryDraw(out TileDefinition? tile)
        ? tile
        : throw new InvalidOperationException("Колода пуста.");

    public bool TryDraw([NotNullWhen(true)] out TileDefinition? tile)
    {
        if (!TryPeek(out tile))
            return false;

        tiles.RemoveAt(0);
        return true;
    }

    private static List<TileDefinition> CopyAndValidate(IEnumerable<TileDefinition> tiles, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(tiles, parameterName);

        var copy = new List<TileDefinition>();
        foreach (TileDefinition tile in tiles)
        {
            if (tile is null)
                throw new ArgumentException("Колода не может содержать пустые плитки.", parameterName);

            copy.Add(tile);
        }

        return copy;
    }

    public override string ToString() => $"Колода: {tiles.Count} плиток";
}
