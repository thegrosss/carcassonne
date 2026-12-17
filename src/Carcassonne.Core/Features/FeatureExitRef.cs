using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

/// <summary>
/// Выход участка, который не состыкован с соседней плиткой: либо клетка за стороной
/// пуста, либо на соседней плите нет однотипного участка с зеркальным выходом.
/// Наличие таких выходов означает, что объект ещё не завершён.
/// </summary>
public readonly record struct FeatureExitRef(FeatureSegmentRef Segment, FeatureExit Exit)
{
    public BoardPosition Position => Segment.Position;

    public string FeatureId => Segment.FeatureId;

    public override string ToString() => $"{Segment} - {Exit.Side}/{Exit.Slot}";
}
