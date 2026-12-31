using Microsoft.EntityFrameworkCore;
using Salon.Contracts;

namespace Salon.Application.Services;

/// <summary>Reading the two log tables. Admin only.</summary>
public class LogsService(IAppDbContext db, ICurrentUser current)
{
    public async Task<PagedResult<AuditLogDto>> AuditAsync(int page, int pageSize, string? entity, string? traceId, CancellationToken ct)
    {
        current.RequireAdmin();
        (page, pageSize) = Clamp(page, pageSize);
        var query = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(entity)) query = query.Where(l => l.EntityName == entity);
        if (!string.IsNullOrWhiteSpace(traceId)) query = query.Where(l => l.TraceId == traceId);

        int total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(l => new AuditLogDto
            {
                Id = l.Id,
                CreatedAt = l.CreatedAt,
                UserName = l.UserName,
                Action = l.Action,
                EntityName = l.EntityName,
                EntityId = l.EntityId,
                OldValues = l.OldValues,
                NewValues = l.NewValues,
                TraceId = l.TraceId,
            })
            .ToListAsync(ct);
        return new PagedResult<AuditLogDto>(items, total, page, pageSize);
    }

    public async Task<PagedResult<ApiRequestLogDto>> RequestsAsync(int page, int pageSize, bool errorsOnly, string? path, CancellationToken ct)
    {
        current.RequireAdmin();
        (page, pageSize) = Clamp(page, pageSize);
        var query = db.ApiRequestLogs.AsNoTracking();
        if (errorsOnly) query = query.Where(l => l.StatusCode >= 400);
        if (!string.IsNullOrWhiteSpace(path)) query = query.Where(l => l.Path.Contains(path));

        int total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(l => new ApiRequestLogDto
            {
                Id = l.Id,
                CreatedAt = l.CreatedAt,
                TraceId = l.TraceId,
                UserName = l.UserName,
                Method = l.Method,
                Path = l.Path,
                QueryString = l.QueryString,
                StatusCode = l.StatusCode,
                DurationMs = l.DurationMs,
                RequestBody = l.RequestBody,
                ResponseBody = l.ResponseBody,
                IpAddress = l.IpAddress,
            })
            .ToListAsync(ct);
        return new PagedResult<ApiRequestLogDto>(items, total, page, pageSize);
    }

    private static (int Page, int PageSize) Clamp(int page, int pageSize) => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 200));
}
