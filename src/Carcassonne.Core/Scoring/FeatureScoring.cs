using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public static class FeatureScoring
{
    internal static (IReadOnlyList<PlayerScore> Scorers, IReadOnlyList<MeeplePlacement> Meeples) ScoreOccupants(
        FeatureGroup feature, IReadOnlyCollection<MeeplePlacement> placements, int points)
    {
        var meeples = MeeplePlacementValidator.FindPlacements(placements, feature);
        return (DetermineScorers(meeples, points), meeples);
    }

    public static IReadOnlyList<PlayerScore> DetermineScorers(
        IEnumerable<MeeplePlacement> placements,
        int pointsPerPlayer)
    {
        ArgumentNullException.ThrowIfNull(placements);
        ArgumentOutOfRangeException.ThrowIfNegative(pointsPerPlayer);

        var counts = placements
            .GroupBy(placement => placement.PlayerId, StringComparer.Ordinal)
            .Select(group => new
            {
                PlayerId = group.Key,
                Meeples = group.Select(placement => placement.Segment).Distinct().Count()
            })
            .ToArray();

        if (counts.Length == 0)
            return [];

        int mostMeeples = counts.Max(count => count.Meeples);

        return counts
            .Where(count => count.Meeples == mostMeeples)
            .OrderBy(count => count.PlayerId, StringComparer.Ordinal)
            .Select(count => new PlayerScore(count.PlayerId, pointsPerPlayer, count.Meeples))
            .ToArray();
    }
}
