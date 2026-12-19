using Carcassonne.Core.Board;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Features;

// Связанные участки образуют один объект. Каждый вид объекта считает свои очки.
public abstract class FeatureGroup(TileFeatureType type, FeatureSegmentRef[] segments, FeatureExitRef[] openExits)
{
    public TileFeatureType Type { get; } = type;
    public IReadOnlyList<FeatureSegmentRef> Segments { get; } = segments;
    public IReadOnlyList<FeatureExitRef> OpenExits { get; } = openExits;
    public IReadOnlyList<BoardPosition> Tiles { get; } = [.. segments.Select(segment => segment.Position).Distinct()];
    public FeatureSegmentRef Key => Segments[0];
    public int SegmentCount => Segments.Count;
    public int TileCount => Tiles.Count;
    public virtual bool IsComplete => OpenExits.Count == 0;
    public bool Contains(FeatureSegmentRef segment) => Segments.Contains(segment);

    public IReadOnlyList<MeeplePlacement> GetMeeples(IEnumerable<MeeplePlacement> meeples) =>
        [.. meeples.Where(meeple => Contains(meeple.Segment))];

    public abstract int GetPoints(GameBoard board, bool final);
}

public sealed class RoadGroup(FeatureSegmentRef[] segments, FeatureExitRef[] exits)
    : FeatureGroup(TileFeatureType.Road, segments, exits)
{
    public override int GetPoints(GameBoard board, bool final) => TileCount;
}

public sealed class CityGroup(FeatureSegmentRef[] segments, FeatureExitRef[] exits, int pennants)
    : FeatureGroup(TileFeatureType.City, segments, exits)
{
    public int PennantCount { get; } = pennants;
    public override int GetPoints(GameBoard board, bool final) =>
        (TileCount + PennantCount) * (final ? 1 : 2);
}

public sealed class MonasteryGroup(FeatureSegmentRef[] segments, FeatureExitRef[] exits, int surroundingTiles)
    : FeatureGroup(TileFeatureType.Monastery, segments, exits)
{
    public int SurroundingTileCount { get; } = surroundingTiles;
    public override bool IsComplete => SurroundingTileCount == 8;
    public override int GetPoints(GameBoard board, bool final) => 1 + SurroundingTileCount;
}

public sealed class FieldGroup(FeatureSegmentRef[] segments, FeatureExitRef[] exits)
    : FeatureGroup(TileFeatureType.Field, segments, exits)
{
    public override int GetPoints(GameBoard board, bool final)
    {
        if (!final)
            return 0;

        HashSet<FeatureGroup> cities = [];
        foreach (var segment in Segments)
        {
            foreach (string cityId in board.GetFeature(segment).AdjacentCityIds)
            {
                var city = board.GetGroup(segment.Position, cityId);
                if (city.IsComplete)
                    cities.Add(city);
            }
        }
        return 3 * cities.Count;
    }
}
