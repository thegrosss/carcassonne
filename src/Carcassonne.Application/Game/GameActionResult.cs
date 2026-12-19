using Carcassonne.Core.Game;
using Carcassonne.Core.Scoring;

namespace Carcassonne.Application.Game;

public sealed record GameActionResult(GameState State, string? Error, IReadOnlyList<FeatureScoreResult> Scoring)
{
    public bool IsSuccess => Error is null;
}
