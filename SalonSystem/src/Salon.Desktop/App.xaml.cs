using System.Windows;
using System.Windows.Threading;
using Salon.Desktop.Services;
using Salon.Desktop.Views;

namespace Salon.Desktop;

public partial class App : Application
{
    public static AppConfig Config { get; private set; } = new();
    public static ApiClient Api { get; private set; } = null!;
    public static ApiHost ApiHost { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Config = AppConfig.Load();
        Fmt.Currency = Config.Currency;
        Loc.Instance.SetLanguage(AppConfig.LoadLanguage());
        Api = new ApiClient(Config.ApiBaseUrl);
        ApiHost = new ApiHost(Config, Api);

        // The server no longer accepts the login: back to the login window, with the reason.
        Api.SessionExpired += () => Dispatcher.BeginInvoke(() => ShowLogin(Loc.T("sessionExpired")));
        DispatcherUnhandledException += OnUnhandledException;
        ShowLogin();
    }

    public void ShowLogin(string? message = null) => SwitchTo(() => new LoginWindow(message));

    public void ShowMain() => SwitchTo(() => new MainWindow());

    // The new window is shown before the old one closes, so the program never has zero windows (which would end it).
    // The old window is noted first: WPF makes the very first window that is created the MainWindow by itself.
    private void SwitchTo(Func<Window> create)
    {
        Window? previous = MainWindow;
        Window next = create();
        MainWindow = next;
        next.Show();
        if (previous is not null && previous != next) previous.Close();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ApiHost.Stop();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // A bug in one screen should not close the whole program in the middle of a working day.
        MessageBox.Show(e.Exception.Message, Config.SalonName, MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
