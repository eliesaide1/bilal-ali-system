using CommunityToolkit.Mvvm.ComponentModel;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.ViewModels;

/// <summary>The login window. On the very first start it creates the admin account instead.</summary>
public partial class LoginViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isStarting = true;

    [ObservableProperty]
    private bool _serverDown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitle), nameof(PasswordLabel), nameof(SubmitLabel))]
    private bool _isSetup;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _name = "";

    [ObservableProperty]
    private string _username = "";

    [ObservableProperty]
    private string _error = "";

    public string SalonName => App.Config.SalonName;
    public string Subtitle => Loc.T(IsSetup ? "auth_firstTime" : "auth_loginToContinue");
    public string PasswordLabel => Loc.T(IsSetup ? "auth_password8" : "auth_password");
    public string SubmitLabel => Loc.T(IsSetup ? "auth_createAccount" : "auth_login");

    public event Action? LoggedIn;

    public LoginViewModel(string? message = null)
    {
        Error = message ?? "";
        Loc.Instance.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(PasswordLabel));
            OnPropertyChanged(nameof(SubmitLabel));
        };
    }

    /// <summary>Makes sure the API is running, then asks it whether the first admin still has to be created.</summary>
    public async Task StartAsync()
    {
        IsStarting = true;
        ServerDown = false;
        try
        {
            if (!await App.ApiHost.EnsureRunningAsync())
            {
                ServerDown = true;
                return;
            }
            IsSetup = (await App.Api.GetAsync<AuthStatusDto>("auth/status")).NeedsSetup;
        }
        catch (ApiException ex)
        {
            ServerDown = true;
            Error = ex.Message;
        }
        finally
        {
            IsStarting = false;
        }
    }

    public async Task SubmitAsync(string password)
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = "";
        try
        {
            AuthResultDto result = IsSetup
                ? await App.Api.PostAsync<AuthResultDto>("auth/setup", new SetupRequest(Name, Username, password))
                : await App.Api.PostAsync<AuthResultDto>("auth/login", new LoginRequest(Username, password));
            App.Api.SignIn(result);
            LoggedIn?.Invoke();
        }
        catch (ApiException ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
