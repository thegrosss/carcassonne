using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Scoring;

public static class FinalScoring
{
    public static IReadOnlyList<FeatureScoreResult> Collect(
        BoardFeatureGraph graph, IReadOnlyList<MeeplePlacement> meeples)
    {
        var results = new List<FeatureScoreResult>();
        foreach (var group in meeples.GroupBy(meeple => graph.GetGroup(meeple.Segment)))
        {
            FeatureGroup feature = group.Key;
            switch (feature.Type)
            {
                case TileFeatureType.Road:
                    var roadScores = FeatureScoring.DetermineScorers(group, feature.TileCount);
                    results.Add(new RoadScoreResult(feature, false, roadScores, []));
                    break;
                case TileFeatureType.City:
                    int pennants = CityScoring.CountPennants(graph, feature);
                    var cityScores = FeatureScoring.DetermineScorers(group, feature.TileCount + pennants);
                    results.Add(new CityScoreResult(feature, false, pennants, cityScores, []));
                    break;
                case TileFeatureType.Monastery:
                    results.Add(MonasteryScoring.ScoreAtEndOfGame(graph, feature.Key, meeples));
                    break;
                case TileFeatureType.Field:
                    int cities = CountCompletedCities(graph, feature);
                    var fieldScores = FeatureScoring.DetermineScorers(group, 3 * cities);
                    results.Add(new FieldScoreResult(feature, cities, fieldScores));
                    break;
            }
        }
        return results;
    }

    private static int CountCompletedCities(BoardFeatureGraph graph, FeatureGroup field)
    {
        var cities = new HashSet<FeatureSegmentRef>();
        foreach (var segment in field.Segments)
        {
            foreach (string cityId in graph.GetFeature(segment).AdjacentCityIds)
            {
                var city = graph.GetGroup(segment.Position, cityId);
                if (city.IsComplete)
                    cities.Add(city.Key);
            }
        }
        return cities.Count;
    }
}
