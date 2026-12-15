using Carcassonne.Core.Features;

namespace Carcassonne.Core.Scoring;

public sealed class FieldScoreResult : FeatureScoreResult
{
    internal FieldScoreResult(FeatureGroup field, int completedCityCount, IReadOnlyList<PlayerScore> scorers)
        : base(field, field.IsComplete, scorers, [])
    {
        CompletedCityCount = completedCityCount;
    }

    public int CompletedCityCount { get; }
}
