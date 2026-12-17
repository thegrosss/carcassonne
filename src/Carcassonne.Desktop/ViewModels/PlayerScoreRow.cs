namespace Carcassonne.Desktop.ViewModels;

public sealed record PlayerScoreRow(
    int Number,
    string Name,
    PlayerColorOption Color,
    int Score,
    int MeeplesLeft,
    bool IsActive);