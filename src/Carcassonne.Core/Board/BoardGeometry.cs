using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Board;

// Единая геометрия поля: порядок сторон, соседние клетки, противоположные стороны
// и зеркальные слоты на общей стороне двух плиток.
public static class BoardGeometry
{
    // Порядок обхода сторон по часовой стрелке, начиная с севера.
    public static IReadOnlyList<TileSide> Sides { get; } =
        Array.AsReadOnly(new[] { TileSide.North, TileSide.East, TileSide.South, TileSide.West });

    public static TileSide Opposite(TileSide side) => side switch
    {
        TileSide.North => TileSide.South,
        TileSide.East => TileSide.West,
        TileSide.South => TileSide.North,
        TileSide.West => TileSide.East,
        _ => throw new ArgumentOutOfRangeException(nameof(side))
    };

    // Стороны соседних плиток читаются в противоположных направлениях
    // (северная слева направо, южная справа налево), поэтому при переходе через общую
    // сторону слот отражается: BeforeCenter <-> AfterCenter, Center остаётся на месте.
    public static EdgeSlot MirrorSlot(EdgeSlot slot) => slot switch
    {
        EdgeSlot.Center => EdgeSlot.Center,
        EdgeSlot.BeforeCenter => EdgeSlot.AfterCenter,
        EdgeSlot.AfterCenter => EdgeSlot.BeforeCenter,
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    // X растёт вправо, Y — вниз.
    public static bool TryGetNeighbor(BoardPosition position, TileSide side, out BoardPosition neighbor)
    {
        var (dx, dy) = side switch
        {
            TileSide.North => (0, -1),
            TileSide.East => (1, 0),
            TileSide.South => (0, 1),
            TileSide.West => (-1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        return TryOffset(position, dx, dy, out neighbor);
    }

    // Восемь клеток вокруг позиции: четыре по сторонам и четыре по диагонали.
    public static IReadOnlyList<BoardPosition> GetSurroundingPositions(BoardPosition position)
    {
        var positions = new List<BoardPosition>(SurroundingOffsets.Length);

        foreach (var (dx, dy) in SurroundingOffsets)
        {
            if (TryOffset(position, dx, dy, out BoardPosition neighbor))
                positions.Add(neighbor);
        }

        return positions;
    }

    private static readonly (int Dx, int Dy)[] SurroundingOffsets =
    [
        (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)
    ];

    private static bool TryOffset(BoardPosition position, int dx, int dy, out BoardPosition neighbor)
    {
        long x = (long)position.X + dx;
        long y = (long)position.Y + dy;

        if (x is < int.MinValue or > int.MaxValue || y is < int.MinValue or > int.MaxValue)
        {
            neighbor = default;
            return false;
        }

        neighbor = new BoardPosition((int)x, (int)y);
        return true;
    }
}
