using Carcassonne.Core.Features;
using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Scoring;

/// <summary>
/// Результат подсчёта очков за дорогу: кто получает очки, сколько очков и какие фигурки
/// возвращаются в запасы. Если дорога не завершена, очки не начисляются, а фигурки остаются
/// на поле.
/// </summary>
public sealed class RoadScoreResult
{
    internal RoadScoreResult(
        FeatureGroup road,
        bool isCompleted,
        IReadOnlyList<PlayerScore> scorers,
        IReadOnlyList<MeeplePlacement> meeplesToReturn)
    {
        Road = road;
        IsCompleted = isCompleted;
        Scorers = scorers;
        MeeplesToReturn = meeplesToReturn;
    }

    public FeatureGroup Road { get; }

    public bool IsCompleted { get; }

    // Число плиток в дороге: за завершённую дорогу это 1 очко за плитку.
    public int TileCount => Road.TileCount;

    // Игроки с наибольшим числом фигурок. Пусто, если дорога не завершена или на ней нет фигурок.
    public IReadOnlyList<PlayerScore> Scorers { get; }

    // Все фигурки, стоявшие на дороге, включая фигурки игроков без большинства:
    // после подсчёта они возвращаются владельцам.
    public IReadOnlyList<MeeplePlacement> MeeplesToReturn { get; }

    public bool HasScorers => Scorers.Count > 0;

    public override string ToString() =>
        $"Дорога из {TileCount} плиток: получателей {Scorers.Count}, к возврату {MeeplesToReturn.Count} фигурок";
}