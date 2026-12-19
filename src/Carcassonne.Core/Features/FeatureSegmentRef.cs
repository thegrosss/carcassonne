using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

// Ссылка на участок конкретной плитки на поле.
public readonly record struct FeatureSegmentRef(BoardPosition Position, string FeatureId)
    : IComparable<FeatureSegmentRef>
{
    // Канонический порядок: сверху вниз, слева направо, затем по идентификатору участка.
    public int CompareTo(FeatureSegmentRef other)
    {
        int byRow = Position.Y.CompareTo(other.Position.Y);
        if (byRow != 0)
            return byRow;

        int byColumn = Position.X.CompareTo(other.Position.X);
        if (byColumn != 0)
            return byColumn;

        return string.CompareOrdinal(FeatureId, other.FeatureId);
    }

    public override string ToString() => $"({Position.X}, {Position.Y}): {FeatureId}";
}

// Незакрытый выход участка.
public readonly record struct FeatureExitRef(FeatureSegmentRef Segment, FeatureExit Exit);
