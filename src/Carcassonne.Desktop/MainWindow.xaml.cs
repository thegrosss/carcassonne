using System.Windows;
using Carcassonne.Desktop.ViewModels;

namespace Carcassonne.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
