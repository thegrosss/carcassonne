using System.Windows.Input;
using ReactiveUI;

namespace Carcassonne.Desktop.ViewModels;

/// <summary>Кружок цвета в строке игрока.</summary>
public sealed class ColorChoice : ReactiveObject
{
    private bool _isAvailable = true;
    private bool _isSelected;

    internal ColorChoice(PlayerColorOption option, Action select)
    {
        Option = option;
        Select = ReactiveCommand.Create(select);
    }

    /// <summary>Цвет.</summary>
    public PlayerColorOption Option { get; }

    /// <summary>Выбор этого цвета.</summary>
    public ICommand Select { get; }

    /// <summary>Цвет свободен или уже принадлежит этому игроку.</summary>
    public bool IsAvailable
    {
        get => _isAvailable;
        internal set => this.RaiseAndSetIfChanged(ref _isAvailable, value);
    }

    /// <summary>Цвет выбран этим игроком.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}