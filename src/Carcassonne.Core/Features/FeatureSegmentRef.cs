using Carcassonne.Core.Board;

namespace Carcassonne.Core.Features;

/// <summary>
/// Ссылка на отдельный участок (сегмент) плитки, размещённой на поле.
/// Идентификатор участка уникален в пределах плитки, поэтому пара
/// «клетка + идентификатор» однозначно определяет сегмент на всём поле.
/// </summary>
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
