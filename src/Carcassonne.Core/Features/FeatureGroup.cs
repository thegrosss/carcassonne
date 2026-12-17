using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

/// <summary>
/// Логический объект поля: все сегменты одного типа, соединённые между собой стыками
/// на общих сторонах соседних плиток. Для дороги это одна дорога целиком, для города —
/// один город, для поля — один участок поля. Сегменты одной плитки, которые её схема
/// не соединяет, в один объект не попадают.
/// </summary>
public sealed class FeatureGroup
{
    private readonly FeatureSegmentRef[] segments;
    private readonly BoardPosition[] tiles;
    private readonly FeatureExitRef[] openExits;

    internal FeatureGroup(
        TileFeatureType type,
        FeatureSegmentRef[] segments,
        BoardPosition[] tiles,
        FeatureExitRef[] openExits)
    {
        Type = type;
        this.segments = segments;
        this.tiles = tiles;
        this.openExits = openExits;
    }

    public TileFeatureType Type { get; }

    public IReadOnlyList<FeatureSegmentRef> Segments => segments;

    // Клетки, занятые объектом, без повторов и в каноническом порядке.
    public IReadOnlyList<BoardPosition> Tiles => tiles;

    public IReadOnlyList<FeatureExitRef> OpenExits => openExits;

    // Канонический ключ объекта — наименьшая ссылка на сегмент.
    public FeatureSegmentRef Key => segments[0];

    public int SegmentCount => segments.Length;

    public int TileCount => tiles.Length;

    /// <summary>
    /// Все выходы сегментов состыкованы с соседними плитками, то есть объект завершён:
    /// у дороги оба конца упираются в перекрёсток, город, монастырь, тупик или образуют петлю.
    /// Для <see cref="TileFeatureType.Monastery"/> свойство неприменимо: у монастыря нет выходов,
    /// его завершённость определяется занятостью восьми окружающих клеток.
    /// </summary>
    public bool IsComplete => openExits.Length == 0;

    public bool Contains(FeatureSegmentRef segment) => Array.IndexOf(segments, segment) >= 0;

    public override string ToString() => $"{Type} {Key} ({segments.Length} сегм.)";
}
