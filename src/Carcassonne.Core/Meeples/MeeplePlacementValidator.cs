using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Players;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Meeples;

public static class MeeplePlacementValidator
{
    public static MeeplePlacementResult Validate(
        BoardFeatureGraph graph,
        Player player,
        IReadOnlyCollection<MeeplePlacement> placements,
        BoardPosition placedTile,
        FeatureSegmentRef segment)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(placements);

        // GetGroup бросает ArgumentException, если такого участка нет на поле:
        // это ошибка вызова, а не нарушение правил хода.
        FeatureGroup group = graph.GetGroup(segment);

        // Фигурка ставится только на плитку, выложенную в этом ходу.
        if (segment.Position != placedTile)
        {
            return new(MeeplePlacementError.NotOnPlacedTile,
                "Фигурку можно ставить лишь на плитку, выложенную в этом ходу.");
        }

        IReadOnlyList<MeeplePlacement> occupants = FindPlacements(placements, group);
        if (occupants.Count > 0)
        {
            return new(MeeplePlacementError.FeatureOccupied,
                $"{DescribeFeature(group.Type)} уже стоит фигурка игрока '{occupants[0].PlayerId}'.");
        }

        if (CountAvailableMeeples(placements, player) == 0)
        {
            return new(MeeplePlacementError.NoMeeplesAvailable,
                $"У игрока '{player.Id}' не осталось свободных фигурок.");
        }

        return new(MeeplePlacementError.None, null);
    }

    // Ищет фигурки на всех сегментах объекта, а не только на выбранной плитке.
    public static IReadOnlyList<MeeplePlacement> FindPlacements(
        IEnumerable<MeeplePlacement> placements,
        FeatureGroup group)
    {
        ArgumentNullException.ThrowIfNull(placements);
        ArgumentNullException.ThrowIfNull(group);

        return placements.Where(placement => group.Contains(placement.Segment)).ToList().AsReadOnly();
    }

    // Занятые фигурки игрока считаются по всем объектам на поле.
    public static int CountUsedMeeples(IEnumerable<MeeplePlacement> placements, string playerId)
    {
        ArgumentNullException.ThrowIfNull(placements);
        ArgumentException.ThrowIfNullOrWhiteSpace(playerId);

        return placements
            .Where(placement => string.Equals(placement.PlayerId, playerId, StringComparison.Ordinal))
            .Select(placement => placement.Segment)
            .Distinct()
            .Count();
    }

    // Свободные фигурки игрока: выданный запас минус уже поставленные фигурки.
    public static int CountAvailableMeeples(IEnumerable<MeeplePlacement> placements, Player player)
    {
        ArgumentNullException.ThrowIfNull(player);

        return Math.Max(0, player.MeepleSupply - CountUsedMeeples(placements, player.Id));
    }

    private static string DescribeFeature(TileFeatureType type) => type switch
    {
        TileFeatureType.Road => "На этой дороге",
        TileFeatureType.City => "В этом городе",
        TileFeatureType.Field => "На этом поле",
        TileFeatureType.Monastery => "В этом монастыре",
        _ => "На этом участке"
    };
}
