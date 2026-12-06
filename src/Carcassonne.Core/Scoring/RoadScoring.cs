using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Подсчёт очков за дорогу. Дорога завершена, когда все её выходы состыкованы с соседними
/// плитками: оба конца упираются в перекрёсток, город, монастырь или тупик, либо дорога
/// образует замкнутый цикл. За завершённую дорогу начисляется по 1 очку за каждую плитку.
/// </summary>
/// <remarks>
/// Кто именно выложил последнюю плитку, на подсчёт не влияет: очки получают владельцы
/// большинства фигурок на дороге, а не игрок, завершивший дорогу.
/// </remarks>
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

        // 1 очко за каждую плитку, входящую в дорогу.
        int points = road.TileCount;

        IReadOnlyList<MeeplePlacement> onRoad = MeeplePlacementValidator.FindPlacements(placements, road);
        IReadOnlyList<PlayerScore> scorers = FeatureScoring.DetermineScorers(onRoad, points);

        return new RoadScoreResult(road, isCompleted: true, scorers, onRoad);
    }
}