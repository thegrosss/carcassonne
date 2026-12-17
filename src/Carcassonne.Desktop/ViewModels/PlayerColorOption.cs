using System.Windows.Media;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Цвет игрока.</summary>
public sealed class PlayerColorOption
{
    /// <summary>Создаёт цвет с кодом, названием, кистью и рисунком фигурки.</summary>
    public PlayerColorOption(string key, string title, Color color, string iconPath)
    {
        Key = key;
        Title = title;
        IconPath = iconPath;

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        Brush = brush;
    }

    /// <summary>Код цвета.</summary>
    public string Key { get; }

    /// <summary>Название цвета для подсказки.</summary>
    public string Title { get; }

    /// <summary>Адрес рисунка фигурки.</summary>
    public string IconPath { get; }

    /// <summary>Кисть для отрисовки.</summary>
    public Brush Brush { get; }

    /// <inheritdoc />
    public override string ToString() => Title;
}