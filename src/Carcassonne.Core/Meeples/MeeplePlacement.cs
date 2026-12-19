using Carcassonne.Core.Features;

namespace Carcassonne.Core.Meeples;

// Фигурка привязана к конкретному участку плитки.
public readonly record struct MeeplePlacement(string PlayerId, FeatureSegmentRef Segment);
