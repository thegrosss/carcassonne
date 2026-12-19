using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public static class RoadScoring
{
    public static RoadScoreResult Score(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(placements);

        FeatureGroup road = graph.GetGroup(segment);

        if (!road.IsComplete)
            return new RoadScoreResult(road, isCompleted: false, scorers: [], meeplesToReturn: []);

        var (scorers, meeples) = FeatureScoring.ScoreOccupants(road, placements, road.TileCount);
        return new RoadScoreResult(road, isCompleted: true, scorers, meeples);
    }
}
