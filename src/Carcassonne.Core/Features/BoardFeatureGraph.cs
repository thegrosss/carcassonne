using System.Diagnostics.CodeAnalysis;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

// Каждый участок соединяется с однотипным участком через зеркальный выход соседней плитки.
// Граф и найденные обходом в ширину группы относятся к одному состоянию поля.
public sealed class BoardFeatureGraph
{
    private readonly Dictionary<FeatureSegmentRef, TileFeature> features = [];
    private readonly Dictionary<(BoardPosition Position, FeatureExit Exit), FeatureSegmentRef> segmentsByExit = [];
    private readonly Dictionary<BoardPosition, IReadOnlyList<FeatureSegmentRef>> segmentsByPosition = [];
    private readonly Dictionary<FeatureSegmentRef, FeatureGroup> groupsBySegment = [];
    private IReadOnlyList<FeatureGroup>? allGroups;

    public static BoardFeatureGraph Build(IReadOnlyDictionary<BoardPosition, TileDefinition> board)
    {
        ArgumentNullException.ThrowIfNull(board);
        return new BoardFeatureGraph(board);
    }

    private BoardFeatureGraph(IReadOnlyDictionary<BoardPosition, TileDefinition> board)
    {
        foreach ((BoardPosition position, TileDefinition tile) in board)
        {
            if (tile is null)
                throw new ArgumentException($"Клетка ({position.X}, {position.Y}) не содержит плитку.", nameof(board));

            var segments = new List<FeatureSegmentRef>(tile.Features.Count);

            foreach (TileFeature feature in tile.Features)
            {
                var segment = new FeatureSegmentRef(position, feature.Id);
                features[segment] = feature;
                segments.Add(segment);

                foreach (FeatureExit exit in feature.Exits)
                    segmentsByExit[(position, exit)] = segment;
            }

            segmentsByPosition[position] = segments.AsReadOnly();
        }
    }

    // Количество сегментов на поле.
    public int SegmentCount => features.Count;

    public IReadOnlyList<FeatureSegmentRef> GetSegmentsAt(BoardPosition position) =>
        segmentsByPosition.TryGetValue(position, out IReadOnlyList<FeatureSegmentRef>? segments) ? segments : [];

    public bool Contains(FeatureSegmentRef segment) => features.ContainsKey(segment);

    // Есть ли плитка в указанной клетке.
    public bool HasTile(BoardPosition position) => segmentsByPosition.ContainsKey(position);

    // Описание участка плитки: тип, выходы и признаки вроде герба.
    public bool TryGetFeature(FeatureSegmentRef segment, [NotNullWhen(true)] out TileFeature? feature) =>
        features.TryGetValue(segment, out feature);

    public TileFeature GetFeature(FeatureSegmentRef segment) =>
        features.TryGetValue(segment, out TileFeature? feature)
            ? feature
            : throw new ArgumentException($"На поле нет участка '{segment}'.", nameof(segment));

    public bool TryGetGroup(FeatureSegmentRef segment, [NotNullWhen(true)] out FeatureGroup? group)
    {
        if (groupsBySegment.TryGetValue(segment, out group))
            return true;

        if (!features.ContainsKey(segment))
        {
            group = null;
            return false;
        }

        group = BuildGroup(segment);
        return true;
    }

    public FeatureGroup GetGroup(FeatureSegmentRef segment) =>
        TryGetGroup(segment, out FeatureGroup? group)
            ? group
            : throw new ArgumentException($"На поле нет участка '{segment}'.", nameof(segment));

    public FeatureGroup GetGroup(BoardPosition position, string featureId) =>
        GetGroup(new FeatureSegmentRef(position, featureId));

    // Все логические объекты, которых касается плитка в указанной клетке.
    public IReadOnlyList<FeatureGroup> GetGroupsAt(BoardPosition position) => GroupsFor(GetSegmentsAt(position));

    // Полное разбиение поля на логические объекты в каноническом порядке ключей.
    public IReadOnlyList<FeatureGroup> GetAllGroups() => allGroups ??= GroupsFor(features.Keys);

    private IReadOnlyList<FeatureGroup> GroupsFor(IEnumerable<FeatureSegmentRef> segments) =>
        Array.AsReadOnly(segments.Select(GetGroup).Distinct().OrderBy(group => group.Key).ToArray());

    public IReadOnlyList<FeatureGroup> GetGroups(TileFeatureType type) =>
        Array.AsReadOnly(GetAllGroups().Where(group => group.Type == type).ToArray());

    // Обход в ширину: собирает все сегменты одного объекта и его незакрытые выходы.
    private FeatureGroup BuildGroup(FeatureSegmentRef start)
    {
        TileFeatureType type = features[start].Type;

        var visited = new HashSet<FeatureSegmentRef> { start };
        var queue = new Queue<FeatureSegmentRef>();
        var openExits = new List<FeatureExitRef>();

        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            FeatureSegmentRef current = queue.Dequeue();

            foreach (FeatureExit exit in features[current].Exits)
            {
                if (TryGetNeighborSegment(current.Position, exit, type, out FeatureSegmentRef neighbor))
                {
                    if (visited.Add(neighbor))
                        queue.Enqueue(neighbor);
                }
                else
                {
                    openExits.Add(new FeatureExitRef(current, exit));
                }
            }
        }

        var segments = visited.Order().ToArray();
        var tiles = visited.Select(segment => segment.Position).Distinct()
            .OrderBy(position => position.Y).ThenBy(position => position.X).ToArray();
        var open = openExits.OrderBy(exit => exit.Segment)
            .ThenBy(exit => exit.Exit.Side).ThenBy(exit => exit.Exit.Slot).ToArray();

        var group = new FeatureGroup(type, segments, tiles, open);

        foreach (FeatureSegmentRef segment in segments)
            groupsBySegment[segment] = group;

        return group;
    }

    // Ищет однотипный участок соседней плитки, который продолжает выход exit.
    private bool TryGetNeighborSegment(
        BoardPosition position,
        FeatureExit exit,
        TileFeatureType type,
        out FeatureSegmentRef neighbor)
    {
        neighbor = default;

        if (!BoardGeometry.TryGetNeighbor(position, exit.Side, out BoardPosition neighborPosition))
            return false;

        var neighborExit = new FeatureExit(
            BoardGeometry.Opposite(exit.Side),
            BoardGeometry.MirrorSlot(exit.Slot));

        if (!segmentsByExit.TryGetValue((neighborPosition, neighborExit), out FeatureSegmentRef candidate))
            return false;

        // Соединяются только однотипные участки: дорога — с дорогой, город — с городом.
        if (features[candidate].Type != type)
            return false;

        neighbor = candidate;
        return true;
    }
}
