namespace Carcassonne.Core.Players;

/// <summary>Участник партии и его запас фигурок.</summary>
public sealed class Player
{
    // В базовой игре для установки доступно семь фигурок: маркер очков фигуркой не считается.
    public const int StandardMeepleSupply = 7;

    public string Id { get; }

    // Сколько фигурок выдано игроку в начале партии.
    public int MeepleSupply { get; }

    public Player(string id, int meepleSupply = StandardMeepleSupply)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentOutOfRangeException.ThrowIfNegative(meepleSupply);

        Id = id;
        MeepleSupply = meepleSupply;
    }

    public override string ToString() => $"Игрок '{Id}' ({MeepleSupply} фигурок)";
}
