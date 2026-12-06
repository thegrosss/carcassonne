using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Подсчёт очков за монастырь. Монастырь завершён, когда заняты все восемь клеток вокруг плитки
/// с монастырём: четыре по сторонам и четыре по диагонали. За завершённый монастырь начисляется
/// 9 очков (1 за плитку монастыря и 8 за окружающие плитки), после чего фигурка возвращается
/// в запас.
/// </summary>
/// <remarks>
/// У монастыря нет выходов, поэтому признак завершённости объекта <see cref="FeatureGroup.IsComplete"/>
/// к нему неприменим — завершённость определяется окружением клетки.
/// Незавершённый монастырь приносит очки в конце партии: 1 за плитку монастыря и по 1 за каждую
/// занятую клетку вокруг.
/// </remarks>
public static class MonasteryScoring
{
    // Вокруг плитки с монастырём восемь клеток.
    public const int SurroundingTileCount = 8;

    private const int PointsPerTile = 1;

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

        // GetGroup бросает ArgumentException, если такого участка нет на поле.
        FeatureGroup monastery = graph.GetGroup(segment);

        int surroundingTiles = CountSurroundingTiles(graph, segment.Position);
        int points = PointsPerTile + surroundingTiles;
        bool isCompleted = surroundingTiles == SurroundingTileCount;

        if (!isCompleted && !isFinalScoring)
            return new MonasteryScoreResult(monastery, isCompleted, surroundingTiles, points, [], []);

        IReadOnlyList<MeeplePlacement> onMonastery = MeeplePlacementValidator.FindPlacements(placements, monastery);
        IReadOnlyList<PlayerScore> scorers = FeatureScoring.DetermineScorers(onMonastery, points);
        IReadOnlyList<MeeplePlacement> meeplesToReturn = isCompleted && !isFinalScoring ? onMonastery : [];

        return new MonasteryScoreResult(monastery, isCompleted, surroundingTiles, points, scorers, meeplesToReturn);
    }
}