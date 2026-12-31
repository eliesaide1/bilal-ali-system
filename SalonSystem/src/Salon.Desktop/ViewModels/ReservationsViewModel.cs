using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;
using Salon.Domain;

namespace Salon.Desktop.ViewModels;

/// <summary>What a reservation hands to the checkout page.</summary>
public record CheckoutPrefill(int ReservationId, int? ClientId, int StylistId, List<int> ServiceIds);

public class ReservationRow(ReservationDto dto)
{
    public ReservationDto Dto { get; } = dto;
    public string Time => Dto.Time.ToString("HH:mm");
    public string Duration => Loc.T("res_minutes", Dto.DurationMin);
    public string Client => Dto.ClientName ?? Loc.T("walkIn");
    public string Notes => Dto.Notes;
    public string Stylist => Dto.StylistName;
    public string Services => string.Join(", ", Dto.ServiceNames);
    public string StatusText => Loc.T("status_" + Dto.Status);
    public string StatusKey => Dto.Status.ToString();
    public bool IsBooked => Dto.Status == ReservationStatus.Booked;
}

public partial class CheckItem(int id, string name, bool isChecked) : ObservableObject
{
    public int Id { get; } = id;
    public string Name { get; } = name;

    [ObservableProperty]
    private bool _isChecked = isChecked;
}

public partial class ReservationEditor : ObservableObject
{
    public int? Id { get; init; }
    public string Title => Loc.T(Id is null ? "res_newTitle" : "res_editTitle");
    public List<CheckItem> Services { get; init; } = [];

    [ObservableProperty]
    private DateTime _date;

    [ObservableProperty]
    private string _timeText = "";

    [ObservableProperty]
    private Option<int>? _stylist;

    [ObservableProperty]
    private Option<int?>? _client;

    [ObservableProperty]
    private bool _isNewClient;

    [ObservableProperty]
    private string _newClientName = "";

    [ObservableProperty]
    private string _newClientPhone = "";

    [ObservableProperty]
    private string _notes = "";
}

public partial class ReservationsViewModel(Action<CheckoutPrefill> onCheckout) : ViewModelBase
{
    private List<ReservationDto> _all = [];
    private List<ServiceDto> _services = [];
    private bool _loaded;

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private ObservableCollection<ReservationRow> _rows = [];

    [ObservableProperty]
    private List<Option<int?>> _stylistFilters = [];

    [ObservableProperty]
    private Option<int?>? _filter;

    [ObservableProperty]
    private List<Option<int>> _activeStylists = [];

    [ObservableProperty]
    private List<Option<int?>> _clientOptions = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    private ReservationEditor? _editor;

    public bool IsEditing => Editor is not null;
    public bool HasNoStylists => _loaded && ActiveStylists.Count == 0;
    public bool IsEmpty => Rows.Count == 0;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var stylists = await App.Api.GetAsync<List<StylistDto>>("stylists");
        _services = await App.Api.GetAsync<List<ServiceDto>>("services");
        SetClients(await App.Api.GetAsync<List<ClientDto>>("clients"));

        ActiveStylists = stylists.Where(s => s.IsActive).Select(s => new Option<int>(s.Id, s.Name)).ToList();
        StylistFilters = [new Option<int?>(null, Loc.T("res_allStylists")), .. stylists.Select(s => new Option<int?>(s.Id, s.Name))];
        Filter = StylistFilters[0];
        _loaded = true;
        OnPropertyChanged(nameof(HasNoStylists));
        await LoadRowsAsync();
    });

    private async Task LoadRowsAsync()
    {
        _all = await App.Api.GetAsync<List<ReservationDto>>($"reservations?date={Date:yyyy-MM-dd}");
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        Rows = new ObservableCollection<ReservationRow>(_all.Where(r => Filter?.Value is null || r.StylistId == Filter.Value).Select(r => new ReservationRow(r)));
        OnPropertyChanged(nameof(IsEmpty));
    }

    private void SetClients(List<ClientDto> clients) =>
        ClientOptions =
        [
            new Option<int?>(null, Loc.T("res_walkInNoRecord")),
            .. clients.Select(c => new Option<int?>(c.Id, string.IsNullOrEmpty(c.Phone) ? c.Name : $"{c.Name} · {c.Phone}")),
        ];

    partial void OnDateChanged(DateTime value) => _ = RunAsync(LoadRowsAsync);

    partial void OnFilterChanged(Option<int?>? value) => ApplyFilter();

    [RelayCommand]
    private void PreviousDay() => Date = Date.AddDays(-1);

    [RelayCommand]
    private void NextDay() => Date = Date.AddDays(1);

    [RelayCommand]
    private void Today() => Date = DateTime.Today;

    [RelayCommand]
    private void New()
    {
        if (ActiveStylists.Count == 0)
        {
            Toast.Error(Loc.T("res_addStylistFirst"));
            return;
        }

        // Suggest the next half hour.
        DateTime now = DateTime.Now;
        DateTime slot = now.Date.AddHours(now.Hour).AddMinutes(now.Minute < 30 ? 30 : 60);
        Editor = new ReservationEditor
        {
            Date = Date,
            TimeText = slot.ToString("HH:mm"),
            Stylist = ActiveStylists.FirstOrDefault(s => s.Value == Filter?.Value) ?? ActiveStylists.FirstOrDefault(),
            Client = ClientOptions[0],
            Services = _services.Where(s => s.IsActive).Select(s => new CheckItem(s.Id, s.Name, false)).ToList(),
        };
    }

    [RelayCommand]
    private void Edit(ReservationRow row)
    {
        var r = row.Dto;
        Editor = new ReservationEditor
        {
            Id = r.Id,
            Date = r.Date.ToDateTime(TimeOnly.MinValue),
            TimeText = r.Time.ToString("HH:mm"),
            Stylist = ActiveStylists.FirstOrDefault(s => s.Value == r.StylistId),
            Client = ClientOptions.FirstOrDefault(c => c.Value == r.ClientId) ?? ClientOptions[0],
            Notes = r.Notes,
            // A service that was switched off later stays listed on the reservations that already have it.
            Services = _services.Where(s => s.IsActive || r.ServiceIds.Contains(s.Id)).Select(s => new CheckItem(s.Id, s.Name, r.ServiceIds.Contains(s.Id))).ToList(),
        };
    }

    [RelayCommand]
    private void CancelEdit() => Editor = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Editor is not { } form) return;
        if (!TimeOnly.TryParseExact(form.TimeText.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            Toast.Error(Loc.T("res_invalidTime"));
            return;
        }
        if (form.Stylist is null)
        {
            Toast.Error(Loc.T("requiredField", Loc.T("stylist")));
            return;
        }

        bool saved = await RunAsync(async () =>
        {
            int? clientId = form.Client?.Value;
            if (form.IsNewClient)
            {
                var created = await App.Api.PostAsync<ClientDto>("clients", new ClientDto { Name = form.NewClientName, Phone = form.NewClientPhone });
                SetClients(await App.Api.GetAsync<List<ClientDto>>("clients"));
                clientId = created.Id;
                // If the booking itself fails below, the new client stays selected instead of being created twice.
                form.IsNewClient = false;
                form.Client = ClientOptions.FirstOrDefault(c => c.Value == created.Id);
            }

            var request = new SaveReservationRequest
            {
                Date = DateOnly.FromDateTime(form.Date),
                Time = time,
                StylistId = form.Stylist.Value,
                ClientId = clientId,
                ServiceIds = form.Services.Where(s => s.IsChecked).Select(s => s.Id).ToList(),
                Notes = form.Notes,
            };
            if (form.Id is { } id) await App.Api.PutAsync<ReservationDto>($"reservations/{id}", request);
            else await App.Api.PostAsync<ReservationDto>("reservations", request);

        });
        if (!saved) return;

        Editor = null;
        if (form.Date.Date == Date.Date) await RunAsync(LoadRowsAsync);
        else Date = form.Date.Date; // jumps to the day of the reservation, which reloads the list
    }

    [RelayCommand]
    private void Checkout(ReservationRow row) =>
        onCheckout(new CheckoutPrefill(row.Dto.Id, row.Dto.ClientId, row.Dto.StylistId, row.Dto.ServiceIds));

    [RelayCommand]
    private Task NoShowAsync(ReservationRow row) => SetStatusAsync(row, ReservationStatus.NoShow, "res_confirmNoShow");

    [RelayCommand]
    private Task CancelReservationAsync(ReservationRow row) => SetStatusAsync(row, ReservationStatus.Cancelled, "res_confirmCancel");

    private async Task SetStatusAsync(ReservationRow row, ReservationStatus status, string confirmKey)
    {
        if (MessageBox.Show(Loc.T(confirmKey), App.Config.SalonName, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        await RunAsync(async () =>
        {
            await App.Api.PostAsync($"reservations/{row.Dto.Id}/status", new SetReservationStatusRequest(status));
            await LoadRowsAsync();
        });
    }
}
