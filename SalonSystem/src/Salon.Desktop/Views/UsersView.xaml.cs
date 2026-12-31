using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Salon.Desktop.ViewModels;

namespace Salon.Desktop.Views;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is UsersViewModel old) old.PropertyChanged -= OnViewModelChanged;
            if (e.NewValue is UsersViewModel vm) vm.PropertyChanged += OnViewModelChanged;
        };
    }

    // A password box cannot be data-bound, so its text is handed to the form here.
    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel { Editor: { } editor }) editor.Password = PasswordBox.Password;
    }

    // Every time a form opens (or closes) the password box starts empty.
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UsersViewModel.Editor)) PasswordBox.Clear();
    }
}
