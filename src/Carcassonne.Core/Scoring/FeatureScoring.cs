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
        List<FeatureGroup> features = [.. board.GetGroupsAt(cell)
            .Where(group => group.Type is TileFeatureType.Road or TileFeatureType.City)];
        BoardPosition[] nearby = [cell, .. BoardGeometry.GetSurroundingPositions(cell)];
        foreach (var position in nearby)
            features.AddRange(board.GetGroupsAt(position).Where(group => group.Type == TileFeatureType.Monastery));

        return [.. features.Where(group => group.IsComplete).Select(group => Score(group))];
    }

    public IReadOnlyList<FeatureScoreResult> FinalScores()
    {
        var occupiedGroups = meeples.Select(meeple => board.GetGroup(meeple.Segment)).Distinct();
        return [.. occupiedGroups.Select(group => Score(group, final: true))];
    }

    public FeatureScoreResult Score(FeatureSegmentRef segment, bool final = false) => Score(board.GetGroup(segment), final);

    public FeatureScoreResult Score(FeatureGroup group, bool final = false)
    {
        int points = group.GetPoints(board, final);
        if (!final && (!group.IsComplete || group.Type == TileFeatureType.Field))
            return new(group, false, points, [], []);

        var occupants = group.GetMeeples(meeples);
        PlayerScore[] playerScores = [.. occupants.GroupBy(meeple => meeple.PlayerId)
            .Select(player => new PlayerScore(player.Key, points, player.Count()))];

        int mostMeeples = playerScores.Length == 0 ? 0 : playerScores.Max(score => score.Meeples);
        PlayerScore[] winners = [.. playerScores.Where(score => score.Meeples == mostMeeples)
            .OrderBy(score => score.PlayerId, StringComparer.Ordinal)];
        return new(group, group.IsComplete, points, winners, final ? [] : occupants);
    }
}
