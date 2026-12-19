using System.Windows.Media;

namespace Carcassonne.Desktop.ViewModels;

public sealed class PlayerColorOption
{
    public PlayerColorOption(string key, string title, Color color, string iconPath)
    {
        Key = key;
        Title = title;
        IconPath = iconPath;

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        Brush = brush;
    }

    public string Key { get; }

    public string Title { get; }

    public string IconPath { get; }

    public Brush Brush { get; }

    public override string ToString() => Title;
}
