using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.ViewModels;

/// <summary>One note or complaint in the list.</summary>
public partial class FeedbackRow(FeedbackDto dto) : ObservableObject
{
    public int Id { get; } = dto.Id;
    public string Name { get; } = $"{dto.FirstName} {dto.LastName}";
    public string Phone { get; } = dto.Phone;
    public string Message { get; } = dto.Message;
    public string KindKey { get; } = dto.Kind.ToString();
    public string KindLabel { get; } = Loc.T("fb_kind_" + dto.Kind);
    public string When { get; } = dto.SubmittedAt.ToString("yyyy-MM-dd HH:mm");

    /// <summary>The start of the message, on one line, for the table.</summary>
    public string Preview { get; } = OneLine(dto.Message, 110);

    private static string OneLine(string text, int max)
    {
        string line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length > max ? line[..max] + "…" : line;
    }

    /// <summary>An Arabic message reads right to left whatever the language of the program.</summary>
    public FlowDirection MessageDirection { get; } = dto.Message.Any(c => c is >= '\u0600' and <= '\u06FF') ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadInfo))]
    private bool _isRead = dto.IsRead;

    private DateTime? _readAt = dto.ReadAt;
    private string? _readBy = dto.ReadByName;

    public string ReadInfo => IsRead && _readAt is { } at ? Loc.T("fb_readBy", _readBy ?? "", at.ToString("yyyy-MM-dd HH:mm")) : "";

    public void Apply(FeedbackDto updated)
    {
        _readAt = updated.ReadAt;
        _readBy = updated.ReadByName;
        IsRead = updated.IsRead;
        OnPropertyChanged(nameof(ReadInfo));
    }
}

/// <summary>Admin only: the notes and complaints clients sent from the website's feedback page.</summary>
public partial class FeedbackViewModel(Action<FeedbackSummaryDto> summaryChanged) : ViewModelBase
{
    private const int PageSize = 50;
    private int _page = 1, _pages = 1;
    private bool _loaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoRows))]
    private List<FeedbackRow> _rows = [];

    [ObservableProperty]
    private FeedbackRow? _selected;

    [ObservableProperty]
    private bool _unreadOnly;

    [ObservableProperty]
    private string _pageText = "";

    /// <summary>Under the title: whether the link to the website works.</summary>
    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _statusIsProblem;

    public bool HasNoRows => _loaded && Rows.Count == 0;

    public override Task LoadAsync() => RunAsync(async () =>
    {
        ShowSummary(await App.Api.GetAsync<FeedbackSummaryDto>("feedback/summary"));
        await LoadPageAsync();
    });

    private async Task LoadPageAsync()
    {
        var page = await App.Api.GetAsync<PagedResult<FeedbackDto>>($"feedback?page={_page}&pageSize={PageSize}&unreadOnly={UnreadOnly}");
        _pages = Math.Max(1, (int)Math.Ceiling(page.Total / (double)PageSize));
        int? selectedId = Selected?.Id;
        _loaded = true;
        Rows = page.Items.Select(dto => new FeedbackRow(dto)).ToList();
        PageText = Loc.T("log_page", _page, _pages, page.Total);

        // Reloading (something new arrived) keeps the message that is open, open.
        _restoring = true;
        Selected = Rows.FirstOrDefault(r => r.Id == selectedId);
        _restoring = false;
    }

    private bool _restoring;

    private void ShowSummary(FeedbackSummaryDto summary)
    {
        summaryChanged(summary);
        StatusIsProblem = !summary.Connected || summary.LastError is not null;
        StatusText = !summary.Connected ? Loc.T("fb_notConnected")
            : summary.LastError is not null ? Loc.T("fb_error", summary.LastError)
            : summary.LastCheckedAt is { } at ? Loc.T("fb_lastChecked", at.ToString("HH:mm:ss"))
            : Loc.T("fb_waiting");
    }

    /// <summary>Opening a message marks it as read.</summary>
    partial void OnSelectedChanged(FeedbackRow? value)
    {
        if (value is { IsRead: false } && !_restoring) _ = SetReadAsync(value, true);
    }

    private Task SetReadAsync(FeedbackRow row, bool read) => RunAsync(async () =>
    {
        row.Apply(await App.Api.PostAsync<FeedbackDto>($"feedback/{row.Id}/read", new SetFeedbackReadRequest(read)));
        ShowSummary(await App.Api.GetAsync<FeedbackSummaryDto>("feedback/summary"));
    });

    partial void OnUnreadOnlyChanged(bool value)
    {
        _page = 1;
        _ = RunAsync(LoadPageAsync);
    }

    /// <summary>Asks the website right now instead of waiting for the next automatic check.</summary>
    [RelayCommand]
    private Task Refresh() => RunAsync(async () =>
    {
        ShowSummary(await App.Api.PostAsync<FeedbackSummaryDto>("feedback/sync", new { }));
        _page = 1;
        await LoadPageAsync();
    });

    [RelayCommand]
    private async Task MarkUnread()
    {
        if (Selected is not { IsRead: true } row) return;
        await SetReadAsync(row, false);
        _restoring = true;
        Selected = null;
        _restoring = false;
    }

    [RelayCommand]
    private void CopyPhone()
    {
        if (Selected is null) return;
        try
        {
            Clipboard.SetText(Selected.Phone);
            Toast.Info(Loc.T("fb_copied", Selected.Phone));
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program is holding the clipboard; the number is still on the screen.
        }
    }

    [RelayCommand]
    private Task Newer() => _page > 1 ? Go(_page - 1) : Task.CompletedTask;

    [RelayCommand]
    private Task Older() => _page < _pages ? Go(_page + 1) : Task.CompletedTask;

    private Task Go(int page)
    {
        _page = page;
        return RunAsync(LoadPageAsync);
    }
}
