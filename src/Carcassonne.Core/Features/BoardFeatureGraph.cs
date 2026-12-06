using System.Diagnostics.CodeAnalysis;
using Carcassonne.Core.Board;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

/// <summary>
/// Граф связности участков поля. Вершина — сегмент плитки, ребро — стык двух выходов
/// на общей стороне соседних плиток. Связные компоненты графа — логические объекты игры
/// (дорога, город, поле), которые участвуют в подсчёте очков.
/// </summary>
/// <remarks>
/// Соединение ищется обходом в ширину (BFS) от заданного сегмента: для каждого выхода
/// проверяется клетка за стороной и наличие на соседней плите однотипного участка с
/// зеркальным выходом. Сегменты одной плитки соединяются только через выходы её схемы,
/// поэтому две независимые дороги на одной плитке (например, на перекрёстке) остаются
/// разными объектами.
/// <para>
/// Граф строится по снимку поля: плитки, добавленные в словарь после <see cref="Build"/>,
/// не учитываются. Найденные объекты кэшируются, поэтому один экземпляр не следует
/// использовать из нескольких потоков одновременно.
/// </para>
/// </remarks>
public sealed class BoardFeatureGraph
{
    private readonly Dictionary<FeatureSegmentRef, TileFeature> features;
    private readonly Dictionary<(BoardPosition Position, FeatureExit Exit), FeatureSegmentRef> segmentsByExit;
    private readonly Dictionary<BoardPosition, IReadOnlyList<FeatureSegmentRef>> segmentsByPosition;
    private readonly Dictionary<FeatureSegmentRef, FeatureGroup> groupsBySegment = [];
    private IReadOnlyList<FeatureGroup>? allGroups;

    private BoardFeatureGraph(
        Dictionary<FeatureSegmentRef, TileFeature> features,
        Dictionary<(BoardPosition, FeatureExit), FeatureSegmentRef> segmentsByExit,
        Dictionary<BoardPosition, IReadOnlyList<FeatureSegmentRef>> segmentsByPosition)
    {
        this.features = features;
        this.segmentsByExit = segmentsByExit;
        this.segmentsByPosition = segmentsByPosition;
    }

    // Поле передаётся в том же виде, что и в TilePlacementValidator.
    public static BoardFeatureGraph Build(IReadOnlyDictionary<BoardPosition, TileDefinition> board)
    {
        ArgumentNullException.ThrowIfNull(board);

        var features = new Dictionary<FeatureSegmentRef, TileFeature>();
        var segmentsByExit = new Dictionary<(BoardPosition, FeatureExit), FeatureSegmentRef>();
        var segmentsByPosition = new Dictionary<BoardPosition, IReadOnlyList<FeatureSegmentRef>>(board.Count);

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

            segmentsByPosition[position] = Array.AsReadOnly(segments.ToArray());
        }

        return new BoardFeatureGraph(features, segmentsByExit, segmentsByPosition);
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
    public IReadOnlyList<FeatureGroup> GetGroupsAt(BoardPosition position)
    {
        if (!segmentsByPosition.TryGetValue(position, out IReadOnlyList<FeatureSegmentRef>? segments))
            return [];

        var groups = new List<FeatureGroup>();
        var seen = new HashSet<FeatureGroup>();

        foreach (FeatureSegmentRef segment in segments)
        {
            FeatureGroup group = GetGroup(segment);
            if (seen.Add(group))
                groups.Add(group);
        }

        groups.Sort(static (left, right) => left.Key.CompareTo(right.Key));
        return groups.AsReadOnly();
    }

    // Полное разбиение поля на логические объекты в каноническом порядке ключей.
    public IReadOnlyList<FeatureGroup> GetAllGroups()
    {
        if (allGroups is not null)
            return allGroups;

        FeatureSegmentRef[] segments = [.. features.Keys];
        Array.Sort(segments);

        var groups = new List<FeatureGroup>();
        foreach (FeatureSegmentRef segment in segments)
        {
            // Объект, найденный ранее через GetGroup, уже построен: добавляем его один раз —
            // когда обход доходит до его канонического (наименьшего) сегмента.
            if (groupsBySegment.TryGetValue(segment, out FeatureGroup? existing))
            {
                if (existing.Key.Equals(segment))
                    groups.Add(existing);

                continue;
            }

            groups.Add(BuildGroup(segment));
        }

        allGroups = groups.AsReadOnly();
        return allGroups;
    }

    public IReadOnlyList<FeatureGroup> GetGroups(TileFeatureType type) =>
        Array.AsReadOnly(GetAllGroups().Where(group => group.Type == type).ToArray());

    // Обход в ширину: собирает все сегменты одного объекта и его незакрытые выходы.
    private FeatureGroup BuildGroup(FeatureSegmentRef start)
    {
        TileFeatureType type = features[start].Type;

        var visited = new HashSet<FeatureSegmentRef> { start };
        var visitedTiles = new HashSet<BoardPosition> { start.Position };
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
                    {
                        queue.Enqueue(neighbor);
                        visitedTiles.Add(neighbor.Position);
                    }
                }
                else
                {
                    openExits.Add(new FeatureExitRef(current, exit));
                }
            }
        }

        FeatureSegmentRef[] segments = [.. visited];
        Array.Sort(segments);

        BoardPosition[] tiles = [.. visitedTiles];
        Array.Sort(tiles, static (left, right) =>
        {
            int byRow = left.Y.CompareTo(right.Y);
            return byRow != 0 ? byRow : left.X.CompareTo(right.X);
        });

        FeatureExitRef[] open = [.. openExits];
        Array.Sort(open, static (left, right) =>
        {
            int bySegment = left.Segment.CompareTo(right.Segment);
            if (bySegment != 0)
                return bySegment;

            int bySide = ((int)left.Exit.Side).CompareTo((int)right.Exit.Side);
            return bySide != 0 ? bySide : ((int)left.Exit.Slot).CompareTo((int)right.Exit.Slot);
        });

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
