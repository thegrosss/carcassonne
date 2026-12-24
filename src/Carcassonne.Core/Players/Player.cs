using Carcassonne.Core.Meeples;

namespace Carcassonne.Core.Players;

public sealed class Player
{
    public const int StandardMeepleSupply = 7;

    public Player(string id, int meepleSupply = StandardMeepleSupply)
    {
        // Эти значения могут быть прочитаны из файла сохранения.
        if (string.IsNullOrWhiteSpace(id) || meepleSupply < 0)
            throw new ArgumentException("Неверные данные игрока.");
        Id = id;
        MeepleSupply = meepleSupply;
    }

    public string Id { get; }
    public int MeepleSupply { get; }

    public int UsedMeeples(IEnumerable<MeeplePlacement> meeples) =>
        meeples.Count(meeple => meeple.PlayerId == Id);

    public int AvailableMeeples(IEnumerable<MeeplePlacement> meeples) =>
        Math.Max(0, MeepleSupply - UsedMeeples(meeples));
}
