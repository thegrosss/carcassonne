using Carcassonne.Core.Board;
using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;
using Carcassonne.Core.Tiles;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Подбор очков за объекты, которые завершились выложенной плиткой: дороги и города, которых
/// коснулась плитка, и монастыри на самой плитке или рядом с ней. Поля в ходе партии не считаются.
/// </summary>
/// <remarks>
/// Метод только собирает результаты готовых правил подсчёта (<see cref="RoadScoring"/>,
/// <see cref="CityScoring"/>, <see cref="MonasteryScoring"/>). Начисление очков и возврат фигурок
/// выполняет партия. Завершённый объект без фигурок тоже попадает в результат — тогда очков
/// никто не получает, но объект считается завершённым.
/// </remarks>
public static class TurnScoring
{
    public static IReadOnlyList<FeatureScoreResult> CollectCompletedFeatures(
        BoardFeatureGraph graph,
        BoardPosition placedTile,
        IReadOnlyCollection<MeeplePlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(placements);

        var results = new List<FeatureScoreResult>();

        // Дороги и города, которых касается выложенная плитка.
        foreach (FeatureGroup group in graph.GetGroupsAt(placedTile))
        {
            FeatureScoreResult? scored = group.Type switch
            {
                TileFeatureType.Road => RoadScoring.Score(graph, group.Key, placements),
                TileFeatureType.City => CityScoring.Score(graph, group.Key, placements),
                _ => null
            };

            if (scored is { IsCompleted: true })
                results.Add(scored);
        }

        // Монастыри: на выложенной плитке и на восьми соседних — любой из них мог быть окружён.
        var positions = new List<BoardPosition> { placedTile };
        positions.AddRange(BoardGeometry.GetSurroundingPositions(placedTile));

        foreach (BoardPosition position in positions)
        {
            foreach (FeatureGroup group in graph.GetGroupsAt(position))
            {
                if (group.Type != TileFeatureType.Monastery)
                    continue;

                MonasteryScoreResult scored = MonasteryScoring.Score(graph, group.Key, placements);
                if (scored.IsCompleted)
                    results.Add(scored);
            }
        }

        return results.AsReadOnly();
    }
}
