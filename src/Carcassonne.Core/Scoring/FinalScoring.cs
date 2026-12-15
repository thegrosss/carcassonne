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
            }
        }
        return results;
    }
}
