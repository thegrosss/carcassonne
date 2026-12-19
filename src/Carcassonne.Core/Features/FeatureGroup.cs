using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

public sealed class FeatureGroup
{
    internal FeatureGroup(TileFeatureType type, FeatureSegmentRef[] segments, BoardPosition[] tiles, FeatureExitRef[] openExits)
    {
        Type = type;
        Segments = Array.AsReadOnly(segments);
        Tiles = Array.AsReadOnly(tiles);
        OpenExits = Array.AsReadOnly(openExits);
    }

    public TileFeatureType Type { get; }
    public IReadOnlyList<FeatureSegmentRef> Segments { get; }
    public IReadOnlyList<BoardPosition> Tiles { get; }
    public IReadOnlyList<FeatureExitRef> OpenExits { get; }

    // Первый сегмент в порядке координат однозначно задаёт объект.
    public FeatureSegmentRef Key => Segments[0];
    public int SegmentCount => Segments.Count;
    public int TileCount => Tiles.Count;

    // Для монастыря завершение проверяют отдельно по восьми соседям.
    public bool IsComplete => OpenExits.Count == 0;
    public bool Contains(FeatureSegmentRef segment) => Segments.Contains(segment);

    public override string ToString() => $"{Type} {Key} ({SegmentCount} сегм.)";
}
