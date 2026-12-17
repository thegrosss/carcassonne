using System.Windows.Input;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Строка настройки: имя и цвет одного игрока.</summary>
public sealed class PlayerDraft : ReactiveObject
{
    private readonly PlayerSetupViewModel _owner;
    private int _number;
    private string _name;
    private PlayerColorOption _color;
    private bool _hasError;
    private string _errorHint = string.Empty;
    private bool _canRemove;

    internal PlayerDraft(PlayerSetupViewModel owner, int number, string name, PlayerColorOption color)
    {
        _owner = owner;
        _number = number;
        _name = name;
        _color = color;

        ColorChoices =
        [
            .. PlayerPalette.All.Select(option => new ColorChoice(option, () => _owner.SelectColor(this, option)))
        ];
        Remove = ReactiveCommand.Create(() => _owner.RemovePlayer(this));
    }

    /// <summary>Номер по порядку хода.</summary>
    public int Number
    {
        get => _number;
        private set => this.RaiseAndSetIfChanged(ref _number, value);
    }

    /// <summary>Имя игрока.</summary>
    public string Name
    {
        get => _name;
        set
        {
            this.RaiseAndSetIfChanged(ref _name, value ?? string.Empty);
            _owner.Refresh();
        }
    }

    /// <summary>Выбранный цвет.</summary>
    public PlayerColorOption Color
    {
        get => _color;
        private set => this.RaiseAndSetIfChanged(ref _color, value);
    }

    /// <summary>Кружки доступных цветов.</summary>
    public IReadOnlyList<ColorChoice> ColorChoices { get; }

    /// <summary>Имя заполнено неверно.</summary>
    public bool HasError
    {
        get => _hasError;
        private set => this.RaiseAndSetIfChanged(ref _hasError, value);
    }

    /// <summary>Что не так с именем.</summary>
    public string ErrorHint
    {
        get => _errorHint;
        private set => this.RaiseAndSetIfChanged(ref _errorHint, value);
    }

    /// <summary>Игрока можно убрать из партии.</summary>
    public bool CanRemove
    {
        get => _canRemove;
        private set => this.RaiseAndSetIfChanged(ref _canRemove, value);
    }

    /// <summary>Убрать игрока из партии.</summary>
    public ICommand Remove { get; }

    internal void ApplyColor(PlayerColorOption color) => Color = color;

    internal void SetNumber(int number) => Number = number;

    internal void SetError(bool hasError, string hint)
    {
        HasError = hasError;
        ErrorHint = hint;
    }

    internal void SetCanRemove(bool canRemove) => CanRemove = canRemove;
}