using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Общие правила начисления очков за объект: очки получают игроки с наибольшим числом фигурок
/// на объекте, а при равенстве — все такие игроки, каждый в полном размере (очки не делятся).
/// </summary>
public static class FeatureScoring
{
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