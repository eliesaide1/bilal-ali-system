using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;
using Salon.Domain;

namespace Salon.Desktop.ViewModels;

public partial class NavItem(string key, string icon, bool adminOnly = false) : ObservableObject
{
    public string Key { get; } = key;
    public string Icon { get; } = icon;
    public bool AdminOnly { get; } = adminOnly;
    public string Label => Loc.T("nav_" + Key);

    /// <summary>Called when this page becomes the selected one.</summary>
    public Action<NavItem>? Selected { get; set; }

    [ObservableProperty]
    private bool _isSelected;

    /// <summary>A number shown next to the label (unread feedback). 0 = nothing shown.</summary>
    [ObservableProperty]
    private int _badge;

    partial void OnIsSelectedChanged(bool value)
    {
        if (value) Selected?.Invoke(this);
    }

    public void RefreshLabel() => OnPropertyChanged(nameof(Label));
}

/// <summary>The main window: the side bar, the current page and the message strip.</summary>
public partial class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(6) };
    private CheckoutPrefill? _prefill;

    // Admin only: asks the API for new feedback from the website while the program is open.
    private readonly DispatcherTimer _feedbackTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly NavItem? _feedbackItem;
    private int _newestFeedbackId = -1;
    private bool _checkingFeedback;

    public MainViewModel()
    {
        bool admin = App.Api.IsAdmin;

        // Icons are glyphs of the "Segoe MDL2 Assets" font that ships with Windows.
        DailyItems = [new NavItem("reservations", "\uE787"), new NavItem("checkout", "\uE7BF"), new NavItem("clients", "\uE716")];
        if (admin) DailyItems.Add(_feedbackItem = new NavItem("feedback", "\uE8BD", adminOnly: true));
        NavItem[] manage =
        [
            new NavItem("stylists", "\uE8C6"), new NavItem("services", "\uE8FD"), new NavItem("products", "\uE7B8"),
            new NavItem("reports", "\uE9D9", adminOnly: true), new NavItem("users", "\uE8D7", adminOnly: true), new NavItem("logs", "\uE81C", adminOnly: true),
        ];
        ManageItems = new ObservableCollection<NavItem>(manage.Where(i => admin || !i.AdminOnly));

        _toastTimer.Tick += (_, _) => DismissToast();
        Toast.Shown += ShowToast;
        Loc.Instance.PropertyChanged += OnLanguageChanged;
        foreach (var item in AllItems) item.Selected = Show;
        DailyItems[0].IsSelected = true;

        if (_feedbackItem is not null)
        {
            _feedbackTimer.Tick += (_, _) => _ = CheckFeedbackAsync();
            _feedbackTimer.Start();
            _ = CheckFeedbackAsync();
        }
    }

    private IEnumerable<NavItem> AllItems => DailyItems.Concat(ManageItems);

    public ObservableCollection<NavItem> DailyItems { get; }
    public ObservableCollection<NavItem> ManageItems { get; }

    public string SalonName => App.Config.SalonName;
    public string UserName => App.Api.User?.Name ?? "";
    public string UserRole => Loc.T("role_" + App.Api.User?.Role);
    public string UserInitial => UserName.Length > 0 ? UserName[..1].ToUpper() : "?";

    [ObservableProperty]
    private ViewModelBase? _current;

    [ObservableProperty]
    private string _toastMessage = "";

    [ObservableProperty]
    private bool _toastIsError;

    public event Action? LoggedOut;

    /// <summary>Opens the page of a side-bar item. Runs whenever an item becomes selected.</summary>
    private void Show(NavItem item)
    {
        if (item.Key != "checkout") _prefill = null;
        foreach (var other in AllItems.Where(i => i != item)) other.IsSelected = false;

        bool admin = App.Api.IsAdmin;
        Current = item.Key switch
        {
            "reservations" => new ReservationsViewModel(OpenCheckout),
            "checkout" => new CheckoutViewModel(_prefill, () => _prefill = null),
            "clients" => new CrudViewModel<ClientDto>("clients", "nav_clients", canEdit: true,
            [
                new FieldDef("Name", "name", FieldType.Text, Required: true),
                new FieldDef("Phone", "phone", FieldType.Text),
                new FieldDef("Notes", "notes", FieldType.Multiline),
            ]),
            "stylists" => new CrudViewModel<StylistDto>("stylists", "nav_stylists", canEdit: admin,
            [
                new FieldDef("Name", "name", FieldType.Text, Required: true),
                new FieldDef("Phone", "phone", FieldType.Text),
                new FieldDef("CommissionPct", "sty_commission", FieldType.Percent, AdminOnly: true),
                new FieldDef("IsActive", "active", FieldType.Bool),
            ]),
            "services" => new CrudViewModel<ServiceDto>("services", "nav_services", canEdit: admin,
            [
                new FieldDef("Name", "svc_service", FieldType.Text, Required: true),
                new FieldDef("Price", "svc_price", FieldType.Money, Required: true),
                new FieldDef("DurationMin", "svc_minutes", FieldType.Int),
                new FieldDef("IsActive", "active", FieldType.Bool),
            ]),
            "products" => new CrudViewModel<ProductDto>("products", "nav_products", canEdit: admin,
            [
                new FieldDef("Name", "prod_product", FieldType.Text, Required: true),
                new FieldDef("Price", "prod_sellPrice", FieldType.Money, Required: true),
                new FieldDef("Cost", "prod_cost", FieldType.Money, AdminOnly: true),
                new FieldDef("Stock", "prod_inStock", FieldType.Int),
                new FieldDef("LowStockAt", "prod_lowStockAt", FieldType.Int),
                new FieldDef("IsActive", "active", FieldType.Bool),
            ]),
            "reports" => new ReportsViewModel(),
            "users" => new UsersViewModel(),
            "logs" => new LogsViewModel(),
            "feedback" => new FeedbackViewModel(ShowFeedbackSummary),
            _ => Current,
        };
        _ = Current?.LoadAsync();
    }

    /// <summary>"Checkout" on a reservation: opens the checkout page with that reservation filled in.</summary>
    private void OpenCheckout(CheckoutPrefill prefill)
    {
        _prefill = prefill;
        DailyItems.First(i => i.Key == "checkout").IsSelected = true;
    }

    private async Task CheckFeedbackAsync()
    {
        if (_checkingFeedback || !App.Api.IsAdmin) return;
        _checkingFeedback = true;
        try
        {
            ShowFeedbackSummary(await App.Api.GetAsync<FeedbackSummaryDto>("feedback/summary"));
        }
        catch (ApiException)
        {
            // A background check: nothing to tell the user. The next one is in half a minute.
        }
        finally
        {
            _checkingFeedback = false;
        }
    }

    /// <summary>Updates the number in the side bar, and announces a message that has just arrived.</summary>
    private void ShowFeedbackSummary(FeedbackSummaryDto summary)
    {
        if (_feedbackItem is null) return;
        _feedbackItem.Badge = summary.Unread;

        bool arrived = _newestFeedbackId >= 0 && summary.NewestId > _newestFeedbackId;
        _newestFeedbackId = Math.Max(_newestFeedbackId, summary.NewestId);
        if (!arrived) return;

        Toast.Info(Loc.T(summary.NewestKind == FeedbackKind.Complaint ? "fb_newComplaint" : "fb_newFeedback", summary.NewestName));
        System.Media.SystemSounds.Asterisk.Play();
        if (Current is FeedbackViewModel page) _ = page.LoadAsync();
    }

    [RelayCommand]
    private void ToggleLanguage() => Loc.Instance.SetLanguage(Loc.Instance.IsArabic ? "en" : "ar");

    [RelayCommand]
    private void Logout()
    {
        App.Api.SignOut();
        LoggedOut?.Invoke();
    }

    [RelayCommand]
    private void DismissToast()
    {
        _toastTimer.Stop();
        ToastMessage = "";
    }

    private void ShowToast(string message, bool isError)
    {
        ToastIsError = isError;
        ToastMessage = message;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    // Texts built in code (table rows, labels with numbers) are rebuilt by reopening the current page.
    private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        foreach (var item in AllItems) item.RefreshLabel();
        OnPropertyChanged(nameof(UserRole));
        if (AllItems.FirstOrDefault(i => i.IsSelected) is { } selected) Show(selected);
    }

    public void Detach()
    {
        Toast.Shown -= ShowToast;
        Loc.Instance.PropertyChanged -= OnLanguageChanged;
        _toastTimer.Stop();
        _feedbackTimer.Stop();
    }
}
