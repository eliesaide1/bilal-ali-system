using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

/// <summary>Money reports. Admin only.</summary>
public class ReportsService(IAppDbContext db, ICurrentUser current, CatalogService catalog)
{
    private const int MaxSalesListed = 500;

    public Task<ReportDto> DailyAsync(DateOnly date, CancellationToken ct) => BuildAsync(date, date, ct);

    public Task<ReportDto> MonthlyAsync(int year, int month, CancellationToken ct)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12) throw AppException.BadRequest("InvalidDate");
        var first = new DateOnly(year, month, 1);
        return BuildAsync(first, first.AddMonths(1).AddDays(-1), ct);
    }

    private async Task<ReportDto> BuildAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        current.RequireAdmin();
        if (from == default || to == default) throw AppException.BadRequest("InvalidDate");

        DateTime start = from.ToDateTime(TimeOnly.MinValue);
        DateTime end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sales = await db.Sales.AsNoTracking().Include(s => s.Items)
            .Where(s => s.CreatedAt >= start && s.CreatedAt < end)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
            .AsSplitQuery()
            .ToListAsync(ct);
        var lowStock = await db.Products.AsNoTracking().Where(p => p.IsActive && p.Stock <= p.LowStockAt).OrderBy(p => p.Name).ToListAsync(ct);

        return new ReportDto
        {
            From = from,
            To = to,
            Totals = new ReportTotalsDto
            {
                Sales = sales.Count,
                Revenue = sales.Sum(s => s.Total),
                Discounts = sales.Sum(s => s.Discount),
                Services = sales.Sum(s => s.ServicesAmount),
                Products = sales.Sum(s => s.ProductsAmount),
                Commission = sales.Sum(s => s.Commission),
            },
            ByMethod = sales.GroupBy(s => s.PaymentMethod)
                .Select(g => new MethodTotalDto(g.Key, g.Count(), g.Sum(s => s.Total)))
                .OrderBy(m => m.Method).ToList(),
            ByStylist = sales.GroupBy(s => s.StylistId)
                .Select(g => new StylistTotalDto(g.First().StylistName, g.Count(), g.Sum(s => s.ServicesAmount), g.Sum(s => s.ProductsAmount), g.Sum(s => s.Commission)))
                .OrderByDescending(s => s.Services + s.Products).ToList(),
            ByItem = sales.SelectMany(s => s.Items).GroupBy(i => (i.Kind, i.RefId))
                .Select(g => new ItemTotalDto(g.Key.Kind, g.OrderByDescending(i => i.Id).First().Name, g.Sum(i => i.Qty), g.Sum(i => i.Amount)))
                .OrderByDescending(i => i.Revenue).ToList(),
            ByDay = sales.GroupBy(s => DateOnly.FromDateTime(s.CreatedAt))
                .Select(g => new DayTotalDto(g.Key, g.Count(), g.Sum(s => s.Total)))
                .OrderBy(d => d.Date).ToList(),
            LowStock = lowStock.Select(catalog.ToDto).ToList(),
            Sales = sales.Take(MaxSalesListed).Select(SalesService.ToDto).ToList(),
        };
    }
}
