using Carcassonne.Core.Board;
using Carcassonne.Core.Features;

namespace Carcassonne.Core.Meeples;

/// <summary>
/// Фигурка игрока, стоящая на конкретном участке плитки. Участок задаётся ссылкой на
/// сегмент, поэтому фигурка привязана не к целой клетке, а к дороге, городу, полю или
/// монастырю на ней.
/// </summary>
public readonly record struct MeeplePlacement(string PlayerId, FeatureSegmentRef Segment)
{
    public BoardPosition Position => Segment.Position;

    public override string ToString() => $"Фигурка '{PlayerId}' на {Segment}";
}
