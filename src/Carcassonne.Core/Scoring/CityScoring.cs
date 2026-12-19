using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public static class CityScoring
{
    public static CityScoreResult Score(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(placements);

        FeatureGroup city = graph.GetGroup(segment);
        int pennants = CountPennants(graph, city);

        if (!city.IsComplete)
            return new CityScoreResult(city, isCompleted: false, pennants, scorers: [], meeplesToReturn: []);

        int points = 2 * (city.TileCount + pennants);
        var (scorers, meeples) = FeatureScoring.ScoreOccupants(city, placements, points);
        return new CityScoreResult(city, isCompleted: true, pennants, scorers, meeples);
    }

    // Гербы всех сегментов города; при объединении городов гербы складываются.
    public static int CountPennants(BoardFeatureGraph graph, FeatureGroup city)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(city);

        return city.Segments.Count(segment => graph.GetFeature(segment).HasPennant);
    }
}
