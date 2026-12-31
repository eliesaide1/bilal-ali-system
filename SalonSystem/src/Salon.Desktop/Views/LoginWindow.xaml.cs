using System.ComponentModel;
using System.Windows;
using Salon.Desktop.Services;
using Salon.Desktop.ViewModels;

namespace Salon.Desktop.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(string? message = null)
    {
        InitializeComponent();
        _vm = new LoginViewModel(message);
        DataContext = _vm;
        _vm.PropertyChanged += OnStateChanged;
        _vm.LoggedIn += () => ((App)Application.Current).ShowMain();
        Loaded += async (_, _) =>
        {
            UpdateForm();
            await _vm.StartAsync();
        };
    }

    // The form is hidden while the API is starting or unreachable.
    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LoginViewModel.IsStarting) or nameof(LoginViewModel.ServerDown)) UpdateForm();
    }

    private void UpdateForm()
    {
        bool ready = !_vm.IsStarting && !_vm.ServerDown;
        Form.Visibility = ready ? Visibility.Visible : Visibility.Collapsed;
        if (ready) UsernameBox.Focus();
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        await _vm.SubmitAsync(PasswordBox.Password);
        if (!string.IsNullOrEmpty(_vm.Error))
        {
            PasswordBox.Clear();
            PasswordBox.Focus();
        }
    }

    private async void Retry_Click(object sender, RoutedEventArgs e) => await _vm.StartAsync();

    private void Language_Click(object sender, RoutedEventArgs e) => Loc.Instance.SetLanguage(Loc.Instance.IsArabic ? "en" : "ar");
}
