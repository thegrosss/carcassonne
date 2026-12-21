using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Board;

public sealed class GameBoard(IReadOnlyDictionary<BoardPosition, TileDefinition> board)
{
    private readonly Dictionary<BoardPosition, TileDefinition> _tiles = new(board);
    private readonly Dictionary<FeatureSegmentRef, FeatureGroup> _groupsBySegment = [];

    public IReadOnlyDictionary<BoardPosition, TileDefinition> Tiles => _tiles;
    public int SegmentCount => _tiles.Values.Sum(tile => tile.Features.Count);
    public bool HasTile(BoardPosition position) => _tiles.ContainsKey(position);

    public void AddTile(BoardPosition position, TileDefinition tile)
    {
        _tiles.Add(position, tile);
        // Новая плитка может соединить уже найденные объекты.
        _groupsBySegment.Clear();
    }

    public PlacementResult ValidatePlacement(BoardPosition position, TileDefinition tile)
    {
        if (HasTile(position))
            return new(PlacementError.Occupied, "Эта клетка уже занята.");

        bool hasNeighbor = false;
        foreach (TileSide side in BoardGeometry.Sides)
        {
            if (!BoardGeometry.TryGetNeighbor(position, side, out var neighborPosition) ||
                !_tiles.TryGetValue(neighborPosition, out var neighbor))
                continue;

            hasNeighbor = true;
            if (tile.GetSide(side) != neighbor.GetSide(BoardGeometry.Opposite(side)))
                return new(PlacementError.SideMismatch,
                    $"Сторона не совпадает с плиткой в клетке ({neighborPosition.X}, {neighborPosition.Y}).");
        }

        return hasNeighbor
            ? new(PlacementError.None, null)
            : new(PlacementError.NoAdjacentTile, "Плитка должна касаться соседней плитки стороной.");
    }

    public IReadOnlyList<TilePlacement> FindLegalPlacements(TileDefinition tile)
    {
        HashSet<BoardPosition> candidates = [];
        foreach (var position in _tiles.Keys)
        {
            foreach (var side in BoardGeometry.Sides)
            {
                if (BoardGeometry.TryGetNeighbor(position, side, out var cell) && !HasTile(cell))
                    candidates.Add(cell);
            }
        }

        List<TilePlacement> placements = [];
        for (int angle = 0; angle < 360; angle += 90)
        {
            var rotated = tile.Rotate(angle);
            foreach (var cell in candidates)
            {
                if (ValidatePlacement(cell, rotated).IsAllowed)
                    placements.Add(new TilePlacement(cell, angle));
            }
        }
        return placements;
    }

    public IReadOnlyList<FeatureSegmentRef> GetSegmentsAt(BoardPosition position) =>
        _tiles.TryGetValue(position, out var tile)
            ? [.. tile.Features.Select(feature => new FeatureSegmentRef(position, feature.Id))]
            : [];

    public bool Contains(FeatureSegmentRef segment) =>
        _tiles.TryGetValue(segment.Position, out var tile) && tile.Features.Any(feature => feature.Id == segment.FeatureId);

    public TileFeature GetFeature(FeatureSegmentRef segment) =>
        _tiles[segment.Position].Features.First(feature => feature.Id == segment.FeatureId);

    public FeatureGroup GetGroup(BoardPosition position, string featureId) => GetGroup(new(position, featureId));

    public FeatureGroup GetGroup(FeatureSegmentRef start)
    {
        if (_groupsBySegment.TryGetValue(start, out var group))
            return group;

        group = BuildGroup(start);
        // Все участки одного объекта ссылаются на одну группу.
        foreach (var segment in group.Segments)
            _groupsBySegment[segment] = group;

        return group;
    }

    private FeatureGroup BuildGroup(FeatureSegmentRef start)
    {
        // Обход в ширину: от участка плитки переходим к соединённым участкам соседних плиток.
        TileFeatureType type = GetFeature(start).Type;
        HashSet<FeatureSegmentRef> visited = [start];
        var queue = new Queue<FeatureSegmentRef>();
        List<FeatureExitRef> openExits = [];
        queue.Enqueue(start);

        while (queue.TryDequeue(out var current))
        {
            var feature = GetFeature(current);
            foreach (var exit in feature.Exits)
            {
                var neighbor = FindConnectedSegment(current.Position, type, exit);
                if (neighbor is not { } connected)
                    openExits.Add(new(current, exit));
                else if (visited.Add(connected))
                    queue.Enqueue(connected);
            }
        }

        FeatureSegmentRef[] segments = [.. visited.Order()];
        FeatureExitRef[] exits = [.. openExits.OrderBy(exit => exit.Segment)
            .ThenBy(exit => exit.Exit.Side).ThenBy(exit => exit.Exit.Slot)];
        return type switch
        {
            TileFeatureType.Road => new RoadGroup(segments, exits),
            TileFeatureType.City => new CityGroup(segments, exits, segments.Count(segment => GetFeature(segment).HasPennant)),
            TileFeatureType.Monastery => new MonasteryGroup(segments, exits, CountSurroundingTiles(start.Position)),
            _ => new FieldGroup(segments, exits)
        };
    }

    private FeatureSegmentRef? FindConnectedSegment(BoardPosition position, TileFeatureType type, FeatureExit exit)
    {
        if (!BoardGeometry.TryGetNeighbor(position, exit.Side, out var neighbor) || !_tiles.TryGetValue(neighbor, out var tile))
            return null;

        var opposite = new FeatureExit(BoardGeometry.Opposite(exit.Side), BoardGeometry.MirrorSlot(exit.Slot));
        var feature = tile.Features.FirstOrDefault(feature => feature.Type == type && feature.Exits.Contains(opposite));
        return feature is null ? null : new FeatureSegmentRef(neighbor, feature.Id);
    }

    public IReadOnlyList<FeatureGroup> GetGroupsAt(BoardPosition position) => CollectGroups(GetSegmentsAt(position));

    public IReadOnlyList<FeatureGroup> GetAllGroups() => CollectGroups(_tiles.Keys.SelectMany(GetSegmentsAt));

    private IReadOnlyList<FeatureGroup> CollectGroups(IEnumerable<FeatureSegmentRef> segments) =>
        [.. segments.Select(GetGroup).Distinct().OrderBy(group => group.Key)];

    public IReadOnlyList<FeatureGroup> GetGroups(TileFeatureType type) =>
        [.. GetAllGroups().Where(group => group.Type == type)];

    public int CountSurroundingTiles(BoardPosition position) => BoardGeometry.GetSurroundingPositions(position).Count(HasTile);

    public PlacementResult ValidateMeeple(Player player, IReadOnlyList<MeeplePlacement> meeples,
        BoardPosition placedTile, FeatureSegmentRef segment)
    {
        if (!Contains(segment))
            throw new ArgumentException($"На клетке ({segment.Position.X}, {segment.Position.Y}) нет участка '{segment.FeatureId}'.");

        if (segment.Position != placedTile)
            return new(PlacementError.NotOnPlacedTile, "Фигурку можно ставить лишь на плитку, выложенную в этом ходу.");

        var group = GetGroup(segment);
        foreach (var meeple in meeples)
        {
            if (group.Contains(meeple.Segment))
                return new(PlacementError.FeatureOccupied,
                    $"{DescribeFeature(group.Type)} уже стоит фигурка игрока '{meeple.PlayerId}'.");
        }

        if (player.AvailableMeeples(meeples) == 0)
            return new(PlacementError.NoMeeplesAvailable, $"У игрока '{player.Id}' не осталось свободных фигурок.");

        return new(PlacementError.None, null);
    }

    private static string DescribeFeature(TileFeatureType type) => type switch
    {
        TileFeatureType.Road => "На этой дороге",
        TileFeatureType.City => "В этом городе",
        TileFeatureType.Field => "На этом поле",
        _ => "В этом монастыре"
    };
}
