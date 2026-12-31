using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.Application.Services;
using Salon.Contracts;

namespace Salon.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController(ReservationsService reservations) : ControllerBase
{
    /// <summary>The reservations of one day, for example /api/reservations?date=2026-12-31</summary>
    [HttpGet]
    public Task<List<ReservationDto>> List([FromQuery] DateOnly date, CancellationToken ct) => reservations.ListAsync(date, ct);

    [HttpPost]
    public Task<ReservationDto> Create(SaveReservationRequest request, CancellationToken ct) => reservations.CreateAsync(request, ct);

    [HttpPut("{id:int}")]
    public Task<ReservationDto> Update(int id, SaveReservationRequest request, CancellationToken ct) => reservations.UpdateAsync(id, request, ct);

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetReservationStatusRequest request, CancellationToken ct)
    {
        await reservations.SetStatusAsync(id, request.Status, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/sales")]
public class SalesController(SalesService sales) : ControllerBase
{
    /// <summary>Checkout: saves the sale, reduces the stock and closes the reservation.</summary>
    [HttpPost]
    public Task<SaleDto> Create(CreateSaleRequest request, CancellationToken ct) => sales.CreateAsync(request, ct);
}

/// <summary>Money reports: admin only.</summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsController(ReportsService reports) : ControllerBase
{
    [HttpGet("daily")]
    public Task<ReportDto> Daily([FromQuery] DateOnly date, CancellationToken ct) => reports.DailyAsync(date, ct);

    [HttpGet("monthly")]
    public Task<ReportDto> Monthly([FromQuery] int year, [FromQuery] int month, CancellationToken ct) => reports.MonthlyAsync(year, month, ct);
}

/// <summary>The audit log and the API call log: admin only.</summary>
[ApiController]
[Route("api/logs")]
[Authorize(Roles = Roles.Admin)]
public class LogsController(LogsService logs) : ControllerBase
{
    [HttpGet("audit")]
    public Task<PagedResult<AuditLogDto>> Audit([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? entity = null,
        [FromQuery] string? traceId = null, CancellationToken ct = default) => logs.AuditAsync(page, pageSize, entity, traceId, ct);

    [HttpGet("requests")]
    public Task<PagedResult<ApiRequestLogDto>> Requests([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] bool errorsOnly = false,
        [FromQuery] string? path = null, CancellationToken ct = default) => logs.RequestsAsync(page, pageSize, errorsOnly, path, ct);
}

/// <summary>Notes and complaints sent from the website's feedback page: admin only.</summary>
[ApiController]
[Route("api/feedback")]
[Authorize(Roles = Roles.Admin)]
public class FeedbackController(FeedbackService feedback) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<FeedbackDto>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default) => feedback.ListAsync(page, pageSize, unreadOnly, ct);

    /// <summary>The unread count for the side bar. Asked once a minute, so it is not written to the request log.</summary>
    [HttpGet("summary")]
    public Task<FeedbackSummaryDto> Summary(CancellationToken ct) => feedback.SummaryAsync(ct);

    [HttpPost("{id:int}/read")]
    public Task<FeedbackDto> SetRead(int id, SetFeedbackReadRequest request, CancellationToken ct) => feedback.SetReadAsync(id, request.IsRead, ct);

    /// <summary>Checks the website right now instead of waiting for the next automatic check.</summary>
    [HttpPost("sync")]
    public Task<FeedbackSummaryDto> Sync(CancellationToken ct) => feedback.CollectNowAsync(ct);
}
