using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

public static class MonasteryScoring
{
    // Вокруг плитки с монастырём восемь клеток.
    public const int SurroundingTileCount = 8;

    // Подсчёт в ходе партии: очки и возврат фигурки — только за завершённый монастырь.
    public static MonasteryScoreResult Score(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements) =>
        Evaluate(graph, segment, placements, isFinalScoring: false);

    // Подсчёт в конце партии: очки получает владелец фигурки даже за незавершённый монастырь.
    // Фигурки не возвращаются — партия окончена.
    public static MonasteryScoreResult ScoreAtEndOfGame(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements) =>
        Evaluate(graph, segment, placements, isFinalScoring: true);

    // Сколько клеток вокруг позиции занято плитками (0..8), включая диагонали.
    public static int CountSurroundingTiles(BoardFeatureGraph graph, BoardPosition position)
    {
        ArgumentNullException.ThrowIfNull(graph);

        return BoardGeometry.GetSurroundingPositions(position).Count(graph.HasTile);
    }

    private static MonasteryScoreResult Evaluate(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements,
        bool isFinalScoring)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(placements);

        FeatureGroup monastery = graph.GetGroup(segment);

        int surroundingTiles = CountSurroundingTiles(graph, segment.Position);
        int points = 1 + surroundingTiles;
        bool isCompleted = surroundingTiles == SurroundingTileCount;

        if (!isCompleted && !isFinalScoring)
            return new MonasteryScoreResult(monastery, isCompleted, surroundingTiles, points, [], []);

        var (scorers, meeples) = FeatureScoring.ScoreOccupants(monastery, placements, points);
        return new MonasteryScoreResult(monastery, isCompleted, surroundingTiles, points, scorers,
            isFinalScoring ? [] : meeples);
    }
}
