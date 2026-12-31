using System.Windows;
using Salon.Desktop.ViewModels;

namespace Salon.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        vm.LoggedOut += () => ((App)Application.Current).ShowLogin();
        DataContext = vm;
        Closed += (_, _) => vm.Detach();
    }
}
