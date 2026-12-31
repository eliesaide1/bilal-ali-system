using Salon.Domain;

namespace Salon.Contracts;

// ---------- login ----------

public record AuthStatusDto(bool NeedsSetup);

public record SetupRequest(string Name, string Username, string Password);

public record LoginRequest(string Username, string Password);

public record AuthResultDto(string Token, DateTime ExpiresAt, UserDto User);

// ---------- users ----------

public class UserDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SaveUserRequest
{
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";

    /// <summary>Required for a new user. When editing, empty keeps the current password.</summary>
    public string? Password { get; set; }
    public UserRole Role { get; set; } = UserRole.Staff;
    public bool IsActive { get; set; } = true;
}

// ---------- stylists / services / products / clients ----------
// The same shape is used to read a record and to save it.

public interface IHasId
{
    int Id { get; set; }
}

public class StylistDto : IHasId
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";

    /// <summary>Admin only: staff always receive null.</summary>
    public decimal? CommissionPct { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ServiceDto : IHasId
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int DurationMin { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ProductDto : IHasId
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }

    /// <summary>Admin only: staff always receive null.</summary>
    public decimal? Cost { get; set; }
    public int Stock { get; set; }
    public int LowStockAt { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Send back the value that was read, so the server can reject an edit made from stale data.</summary>
    public string? RowVersion { get; set; }
}

public class ClientDto : IHasId
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Notes { get; set; } = "";
}

// ---------- reservations ----------

public class ReservationDto
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public int DurationMin { get; set; }
    public int StylistId { get; set; }
    public string StylistName { get; set; } = "";
    public int? ClientId { get; set; }
    public string? ClientName { get; set; }
    public List<int> ServiceIds { get; set; } = [];
    public List<string> ServiceNames { get; set; } = [];
    public string Notes { get; set; } = "";
    public ReservationStatus Status { get; set; }
}

public class SaveReservationRequest
{
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public int StylistId { get; set; }
    public int? ClientId { get; set; }
    public List<int> ServiceIds { get; set; } = [];
    public string? Notes { get; set; }
}

public record SetReservationStatusRequest(ReservationStatus Status);

// ---------- sales ----------

public record SaleLineRequest(ItemKind Kind, int Id, int Qty);

public class CreateSaleRequest
{
    public List<SaleLineRequest> Items { get; set; } = [];
    public int? StylistId { get; set; }
    public int? ClientId { get; set; }
    public int? ReservationId { get; set; }
    public decimal Discount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
}

public class SaleItemDto
{
    public ItemKind Kind { get; set; }
    public int RefId { get; set; }
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Qty { get; set; }
    public decimal Amount => UnitPrice * Qty;
}

public class SaleDto
{
    /// <summary>Also the receipt number.</summary>
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public int? StylistId { get; set; }
    public string StylistName { get; set; } = "";
    public int? ReservationId { get; set; }
    public List<SaleItemDto> Items { get; set; } = [];
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string CashierName { get; set; } = "";
}

// ---------- reports (admin) ----------

public class ReportDto
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public ReportTotalsDto Totals { get; set; } = new();
    public List<MethodTotalDto> ByMethod { get; set; } = [];
    public List<StylistTotalDto> ByStylist { get; set; } = [];
    public List<ItemTotalDto> ByItem { get; set; } = [];
    public List<DayTotalDto> ByDay { get; set; } = [];
    public List<ProductDto> LowStock { get; set; } = [];
    public List<SaleDto> Sales { get; set; } = [];
}

public class ReportTotalsDto
{
    public int Sales { get; set; }
    public decimal Revenue { get; set; }
    public decimal Discounts { get; set; }
    public decimal Services { get; set; }
    public decimal Products { get; set; }
    public decimal Commission { get; set; }
}

public record MethodTotalDto(PaymentMethod Method, int Sales, decimal Amount);

public record StylistTotalDto(string Name, int Clients, decimal Services, decimal Products, decimal Commission);

public record ItemTotalDto(ItemKind Kind, string Name, int Qty, decimal Revenue);

public record DayTotalDto(DateOnly Date, int Sales, decimal Revenue);

// ---------- logs (admin) ----------

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);

public class AuditLogDto
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string TraceId { get; set; } = "";
}

public class ApiRequestLogDto
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TraceId { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
    public string QueryString { get; set; } = "";
    public int StatusCode { get; set; }
    public int DurationMs { get; set; }
    public string? RequestBody { get; set; }
    public string? ResponseBody { get; set; }
    public string IpAddress { get; set; } = "";
}

// ---------- feedback from the website (admin) ----------

public class FeedbackDto
{
    public int Id { get; set; }
    public FeedbackKind Kind { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Message { get; set; } = "";
    public string Language { get; set; } = "en";
    public DateTime SubmittedAt { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? ReadByName { get; set; }
}

/// <summary>What the side bar needs: how many are unread, and whether the link to the website works.</summary>
public class FeedbackSummaryDto
{
    public int Unread { get; set; }

    /// <summary>Id of the newest message, 0 when there is none. Grows when something new arrives.</summary>
    public int NewestId { get; set; }
    public string NewestName { get; set; } = "";
    public FeedbackKind NewestKind { get; set; }

    /// <summary>False until the website address and key are set in the API's appsettings.json.</summary>
    public bool Connected { get; set; }
    public DateTime? LastCheckedAt { get; set; }

    /// <summary>Why the last check of the website failed; null when it worked.</summary>
    public string? LastError { get; set; }
}

public record SetFeedbackReadRequest(bool IsRead);

public record ErrorResponse(string Error, string TraceId);
