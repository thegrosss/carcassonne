using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public sealed record FeatureScoreResult(FeatureGroup Feature, bool IsCompleted, int Points,
    IReadOnlyList<PlayerScore> Scorers, IReadOnlyList<MeeplePlacement> MeeplesToReturn);

public readonly record struct PlayerScore(string PlayerId, int Points, int Meeples);
