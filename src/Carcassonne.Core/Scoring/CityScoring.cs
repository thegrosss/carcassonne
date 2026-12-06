using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Подсчёт очков за город. Город завершён, когда все его выходы состыкованы с городскими
/// участками соседних плиток, то есть город полностью окружён. За завершённый город
/// начисляется по 2 очка за каждую плитку и по 2 очка за каждый герб.
/// </summary>
/// <remarks>
/// Город — такой же связный объект, как дорога: он может состоять из многих сегментов на
/// разных плитках. Две независимые части города на одной плите остаются разными городами.
/// Кто именно выложил последнюю плитку, на подсчёт не влияет.
/// </remarks>
public static class CityScoring
{
    // 2 очка за плитку и 2 очка за герб (щит).
    private const int PointsPerTile = 2;
    private const int PointsPerPennant = 2;

    public static CityScoreResult Score(
        BoardFeatureGraph graph,
        FeatureSegmentRef segment,
        IReadOnlyCollection<MeeplePlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(placements);

        FeatureGroup city = graph.GetGroup(segment);
        int pennants = CountPennants(graph, city);

        if (!city.IsComplete)
            return new CityScoreResult(city, isCompleted: false, pennants, scorers: [], meeplesToReturn: []);

        int points = city.TileCount * PointsPerTile + pennants * PointsPerPennant;

        IReadOnlyList<MeeplePlacement> onCity = MeeplePlacementValidator.FindPlacements(placements, city);
        IReadOnlyList<PlayerScore> scorers = FeatureScoring.DetermineScorers(onCity, points);

        return new CityScoreResult(city, isCompleted: true, pennants, scorers, onCity);
    }

    // Гербы всех сегментов города; при объединении городов гербы складываются.
    public static int CountPennants(BoardFeatureGraph graph, FeatureGroup city)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(city);

        return city.Segments.Count(segment => graph.GetFeature(segment).HasPennant);
    }
}