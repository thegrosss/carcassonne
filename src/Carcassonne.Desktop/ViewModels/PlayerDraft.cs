using System.Windows.Input;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

public sealed class PlayerDraft : ReactiveObject
{
    private readonly PlayerSetupViewModel _owner;
    private int _number;
    private string _name;
    private PlayerColorOption _color;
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

    public int Number
    {
        get => _number;
        internal set => this.RaiseAndSetIfChanged(ref _number, value);
    }

    public string Name
    {
        get => _name;
        set
        {
            this.RaiseAndSetIfChanged(ref _name, value ?? string.Empty);
            _owner.Refresh();
        }
    }

    public PlayerColorOption Color
    {
        get => _color;
        internal set => this.RaiseAndSetIfChanged(ref _color, value);
    }

    public IReadOnlyList<ColorChoice> ColorChoices { get; }
    public bool HasError => ErrorHint.Length > 0;
    public string ErrorHint => _errorHint;

    public bool CanRemove
    {
        get => _canRemove;
        internal set => this.RaiseAndSetIfChanged(ref _canRemove, value);
    }

    public ICommand Remove { get; }

    internal void SetError(string hint)
    {
        this.RaiseAndSetIfChanged(ref _errorHint, hint, nameof(ErrorHint));
        this.RaisePropertyChanged(nameof(HasError));
    }
}

public sealed class ColorChoice : ReactiveObject
{
    private bool _isAvailable = true;
    private bool _isSelected;

    internal ColorChoice(PlayerColorOption option, Action select)
    {
        Option = option;
        Select = ReactiveCommand.Create(select);
    }

    public PlayerColorOption Option { get; }

    public ICommand Select { get; }

    public bool IsAvailable
    {
        get => _isAvailable;
        internal set => this.RaiseAndSetIfChanged(ref _isAvailable, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}
