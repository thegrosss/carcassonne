using System.Windows.Media;

namespace Carcassonne.Desktop.ViewModels;

public static class PlayerPalette
{
    private const string IconRoot = "pack://application:,,,/Carcassonne.Desktop;component/Assets/";

    public static IReadOnlyList<PlayerColorOption> All { get; } =
    [
        new("red", "Красный", Color.FromRgb(0xC0, 0x39, 0x2B), IconRoot + "MeepleRed.png"),
        new("blue", "Синий", Color.FromRgb(0x2E, 0x6D, 0xB4), IconRoot + "MeepleBlue.png"),
        new("green", "Зелёный", Color.FromRgb(0x3B, 0x8C, 0x4A), IconRoot + "MeepleGreen.png"),
        new("yellow", "Жёлтый", Color.FromRgb(0xE0, 0xB1, 0x2F), IconRoot + "MeepleYellow.png"),
        new("black", "Чёрный", Color.FromRgb(0x2B, 0x2B, 0x2B), IconRoot + "MeepleBlack.png")
    ];

    public static PlayerColorOption ByKey(string key) =>
        All.FirstOrDefault(color => string.Equals(color.Key, key, StringComparison.Ordinal))
        ?? throw new ArgumentException($"Неизвестный цвет игрока: '{key}'.", nameof(key));
}

public sealed class PlayerColorOption(string key, string title, Color color, string iconPath)
{
    public string Key { get; } = key;
    public string Title { get; } = title;
    public string IconPath { get; } = iconPath;
    public Brush Brush { get; } = CreateBrush(color);

    private static Brush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public override string ToString() => Title;
}
