using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public sealed class RoadScoreResult : FeatureScoreResult
{
    internal RoadScoreResult(
        FeatureGroup road,
        bool isCompleted,
        IReadOnlyList<PlayerScore> scorers,
        IReadOnlyList<MeeplePlacement> meeplesToReturn)
        : base(road, isCompleted, scorers, meeplesToReturn)
    {
    }

    public FeatureGroup Road => Feature;

    public override string ToString() =>
        $"Дорога из {TileCount} плиток: получателей {Scorers.Count}, к возврату {MeeplesToReturn.Count} фигурок";
}
