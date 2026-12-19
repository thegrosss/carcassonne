using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Scoring;

public sealed class FeatureScoring(GameBoard board, IReadOnlyList<MeeplePlacement> meeples)
{
    // После хода проверяем дороги и города на новой плитке и монастыри вокруг неё.
    public IReadOnlyList<FeatureScoreResult> CompletedAt(BoardPosition cell)
    {
        List<FeatureGroup> features = [];
        features.AddRange(board.GetGroupsAt(cell).Where(group => group.Type is TileFeatureType.Road or TileFeatureType.City));
        BoardPosition[] nearby = [cell, .. BoardGeometry.GetSurroundingPositions(cell)];
        foreach (var position in nearby)
            features.AddRange(board.GetGroupsAt(position).Where(group => group.Type == TileFeatureType.Monastery));

        return [.. features.Where(group => group.IsComplete).Select(group => Score(group))];
    }

    public IReadOnlyList<FeatureScoreResult> FinalScores() =>
        [.. meeples.Select(meeple => board.GetGroup(meeple.Segment)).Distinct().Select(group => Score(group, final: true))];

    public FeatureScoreResult Score(FeatureSegmentRef segment, bool final = false) => Score(board.GetGroup(segment), final);

    public FeatureScoreResult Score(FeatureGroup group, bool final = false)
    {
        int points = group.GetPoints(board, final);
        if (!final && (!group.IsComplete || group.Type == TileFeatureType.Field))
            return new(group, false, points, [], []);

        var occupants = group.GetMeeples(meeples);
        PlayerScore[] scores = [.. occupants.GroupBy(meeple => meeple.PlayerId)
            .Select(player => new PlayerScore(player.Key, points, player.Count()))];

        int maximum = scores.Length == 0 ? 0 : scores.Max(score => score.Meeples);
        PlayerScore[] winners = [.. scores.Where(score => score.Meeples == maximum)
            .OrderBy(score => score.PlayerId, StringComparer.Ordinal)];
        return new(group, group.IsComplete, points, winners, final ? [] : occupants);
    }
}
