using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Результат подсчёта очков за город: получатели очков, число гербов и фигурки, которые
/// возвращаются в запасы. Если город не завершён, очки не начисляются, а фигурки остаются
/// на поле.
/// </summary>
public sealed class CityScoreResult : FeatureScoreResult
{
    internal CityScoreResult(
        FeatureGroup city,
        bool isCompleted,
        int pennantCount,
        IReadOnlyList<PlayerScore> scorers,
        IReadOnlyList<MeeplePlacement> meeplesToReturn)
        : base(city, isCompleted, scorers, meeplesToReturn)
    {
        PennantCount = pennantCount;
    }

    public FeatureGroup City => Feature;

    // Гербы всех участков города: каждый добавляет городу очки.
    public int PennantCount { get; }

    public override string ToString() =>
        $"Город из {TileCount} плиток и {PennantCount} гербов: получателей {Scorers.Count}, к возврату {MeeplesToReturn.Count} фигурок";
}