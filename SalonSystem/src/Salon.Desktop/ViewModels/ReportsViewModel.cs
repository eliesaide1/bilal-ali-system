using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Salon.Contracts;
using Salon.Desktop.Services;

namespace Salon.Desktop.ViewModels;

public record StatCard(string Label, string Value, bool Highlight = false);

public record StylistReportRow(string Name, int Clients, string Services, string Products, string Commission);

public record ItemReportRow(string Name, string Type, int Qty, string Revenue);

public record DayReportRow(string Date, int Sales, string Revenue);

public record LowStockRow(string Name, int Stock, int AlertAt);

public record SaleReportRow(int Number, string When, string Client, string Stylist, string Items, string Paid, string Discount, string Total, string Cashier);

/// <summary>Admin only: the daily and the monthly money report.</summary>
public partial class ReportsViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMonthly))]
    private bool _isDaily = true;

    [ObservableProperty]
    private DateTime _date = DateTime.Today;

    [ObservableProperty]
    private string _periodText = "";

    [ObservableProperty]
    private List<StatCard> _cards = [];

    [ObservableProperty]
    private List<StylistReportRow> _byStylist = [];

    [ObservableProperty]
    private List<ItemReportRow> _byItem = [];

    [ObservableProperty]
    private List<DayReportRow> _byDay = [];

    [ObservableProperty]
    private List<LowStockRow> _lowStock = [];

    [ObservableProperty]
    private List<SaleReportRow> _sales = [];

    public bool IsMonthly
    {
        get => !IsDaily;
        set => IsDaily = !value;
    }

    public override Task LoadAsync() => RunAsync(async () =>
    {
        var culture = CultureInfo.GetCultureInfo(Loc.Instance.IsArabic ? "ar" : "en-GB");
        ReportDto report = IsDaily
            ? await App.Api.GetAsync<ReportDto>($"reports/daily?date={Date:yyyy-MM-dd}")
            : await App.Api.GetAsync<ReportDto>($"reports/monthly?year={Date.Year}&month={Date.Month}");
        PeriodText = Date.ToString(IsDaily ? "dddd, d MMMM yyyy" : "MMMM yyyy", culture);

        var t = report.Totals;
        Cards =
        [
            new StatCard(Loc.T("rep_income"), Fmt.Money(t.Revenue), Highlight: true),
            new StatCard(Loc.T("rep_sales"), t.Sales.ToString()),
            new StatCard(Loc.T("nav_services"), Fmt.Money(t.Services)),
            new StatCard(Loc.T("nav_products"), Fmt.Money(t.Products)),
            new StatCard(Loc.T("rep_discountsGiven"), Fmt.Money(t.Discounts)),
            new StatCard(Loc.T("rep_commissionDue"), Fmt.Money(t.Commission)),
            .. report.ByMethod.Select(m => new StatCard(Loc.T("rep_paidBy", Loc.T("pay_" + m.Method)), Fmt.Money(m.Amount))),
        ];
        ByStylist = report.ByStylist
            .Select(s => new StylistReportRow(s.Name.Length == 0 ? Loc.T("rep_noStylist") : s.Name, s.Clients, Fmt.Money(s.Services), Fmt.Money(s.Products), Fmt.Money(s.Commission)))
            .ToList();
        ByItem = report.ByItem.Select(i => new ItemReportRow(i.Name, Loc.T("kind_" + i.Kind), i.Qty, Fmt.Money(i.Revenue))).ToList();
        ByDay = report.ByDay.Select(d => new DayReportRow(d.Date.ToString("yyyy-MM-dd"), d.Sales, Fmt.Money(d.Revenue))).ToList();
        LowStock = report.LowStock.Select(p => new LowStockRow(p.Name, p.Stock, p.LowStockAt)).ToList();
        Sales = report.Sales.Select(s => new SaleReportRow(
            s.Id,
            s.CreatedAt.ToString(IsDaily ? "HH:mm" : "yyyy-MM-dd HH:mm"),
            s.ClientId is null ? Loc.T("walkIn") : s.ClientName,
            s.StylistName,
            string.Join(", ", s.Items.Select(i => i.Qty > 1 ? $"{i.Name} × {i.Qty}" : i.Name)),
            Loc.T("pay_" + s.PaymentMethod),
            s.Discount > 0 ? Fmt.Money(s.Discount) : "",
            Fmt.Money(s.Total),
            s.CashierName)).ToList();
    });

    partial void OnIsDailyChanged(bool value) => _ = LoadAsync();

    partial void OnDateChanged(DateTime value) => _ = LoadAsync();

    [RelayCommand]
    private void Previous() => Date = IsDaily ? Date.AddDays(-1) : Date.AddMonths(-1);

    [RelayCommand]
    private void Next() => Date = IsDaily ? Date.AddDays(1) : Date.AddMonths(1);

    [RelayCommand]
    private void Today() => Date = DateTime.Today;
}
