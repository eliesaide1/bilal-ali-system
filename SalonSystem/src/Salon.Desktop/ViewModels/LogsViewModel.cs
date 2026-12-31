using System.Text.Encodings.Web;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.ViewModels;

/// <summary>Admin only: every API call (with its body, response and execution time) and every data change.</summary>
public partial class LogsViewModel : ViewModelBase
{
    private const int PageSize = 50;
    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private int _requestPage = 1, _requestPages = 1, _auditPage = 1, _auditPages = 1;

    [ObservableProperty]
    private List<ApiRequestLogDto> _requests = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RequestBody), nameof(ResponseBody))]
    private ApiRequestLogDto? _selectedRequest;

    [ObservableProperty]
    private string _requestPageText = "";

    [ObservableProperty]
    private bool _errorsOnly;

    [ObservableProperty]
    private List<AuditLogDto> _audit = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OldValues), nameof(NewValues))]
    private AuditLogDto? _selectedAudit;

    [ObservableProperty]
    private string _auditPageText = "";

    public string RequestBody => Format(SelectedRequest?.RequestBody);
    public string ResponseBody => Format(SelectedRequest?.ResponseBody);
    public string OldValues => Format(SelectedAudit?.OldValues);
    public string NewValues => Format(SelectedAudit?.NewValues);

    public override async Task LoadAsync()
    {
        await LoadRequestsAsync();
        await LoadAuditAsync();
    }

    private Task LoadRequestsAsync() => RunAsync(async () =>
    {
        var page = await App.Api.GetAsync<PagedResult<ApiRequestLogDto>>($"logs/requests?page={_requestPage}&pageSize={PageSize}&errorsOnly={ErrorsOnly}");
        _requestPages = Math.Max(1, (int)Math.Ceiling(page.Total / (double)PageSize));
        Requests = page.Items;
        RequestPageText = Loc.T("log_page", _requestPage, _requestPages, page.Total);
    });

    private Task LoadAuditAsync() => RunAsync(async () =>
    {
        var page = await App.Api.GetAsync<PagedResult<AuditLogDto>>($"logs/audit?page={_auditPage}&pageSize={PageSize}");
        _auditPages = Math.Max(1, (int)Math.Ceiling(page.Total / (double)PageSize));
        Audit = page.Items;
        AuditPageText = Loc.T("log_page", _auditPage, _auditPages, page.Total);
    });

    partial void OnErrorsOnlyChanged(bool value)
    {
        _requestPage = 1;
        _ = LoadRequestsAsync();
    }

    [RelayCommand]
    private Task Refresh()
    {
        _requestPage = _auditPage = 1;
        return LoadAsync();
    }

    [RelayCommand]
    private Task RequestsNewer() => _requestPage > 1 ? GoRequests(_requestPage - 1) : Task.CompletedTask;

    [RelayCommand]
    private Task RequestsOlder() => _requestPage < _requestPages ? GoRequests(_requestPage + 1) : Task.CompletedTask;

    [RelayCommand]
    private Task AuditNewer() => _auditPage > 1 ? GoAudit(_auditPage - 1) : Task.CompletedTask;

    [RelayCommand]
    private Task AuditOlder() => _auditPage < _auditPages ? GoAudit(_auditPage + 1) : Task.CompletedTask;

    private Task GoRequests(int page)
    {
        _requestPage = page;
        return LoadRequestsAsync();
    }

    private Task GoAudit(int page)
    {
        _auditPage = page;
        return LoadAuditAsync();
    }

    /// <summary>JSON is shown indented; anything else as it is.</summary>
    private static string Format(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        try
        {
            using var document = JsonDocument.Parse(text);
            return JsonSerializer.Serialize(document.RootElement, Pretty);
        }
        catch (JsonException)
        {
            return text;
        }
    }
}
