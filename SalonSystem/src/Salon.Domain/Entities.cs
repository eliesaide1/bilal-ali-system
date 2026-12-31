namespace Salon.Domain;

public class User
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public int FailedLogins { get; set; }
    public DateTime? LockoutUntil { get; set; }

    /// <summary>Changes whenever the password, role or active flag changes, which ends existing sessions.</summary>
    public string SecurityStamp { get; set; } = NewStamp();
    public DateTime CreatedAt { get; set; }

    public bool IsLockedOut(DateTime now) => LockoutUntil is { } until && until > now;

    public void RegisterFailedLogin(DateTime now)
    {
        FailedLogins++;
        if (FailedLogins >= MaxFailedLogins)
        {
            FailedLogins = 0;
            LockoutUntil = now.Add(LockoutDuration);
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLogins = 0;
        LockoutUntil = null;
    }

    public void RenewSecurityStamp() => SecurityStamp = NewStamp();

    private static string NewStamp() => Guid.NewGuid().ToString("N");
}

public class Stylist
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";

    /// <summary>Percent of service income paid to the stylist (0-100).</summary>
    public decimal CommissionPct { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int DurationMin { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Cost { get; set; }
    public int Stock { get; set; }
    public int LowStockAt { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Changes on every update, so an edit made from stale data is rejected instead of undoing a sale.</summary>
    public byte[] RowVersion { get; set; } = [];

    public bool IsLowStock => IsActive && Stock <= LowStockAt;
}

public class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Notes { get; set; } = "";
}

public class Reservation
{
    public const int DefaultDurationMin = 30;

    public int Id { get; set; }
    public DateOnly ReservationDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public int DurationMin { get; set; }
    public int StylistId { get; set; }
    public Stylist? Stylist { get; set; }
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
    public string Notes { get; set; } = "";
    public ReservationStatus Status { get; set; } = ReservationStatus.Booked;
    public DateTime CreatedAt { get; set; }
    public List<ReservationService> Services { get; set; } = [];

    /// <summary>A reservation keeps the stylist busy while it is booked or done.</summary>
    public bool HoldsTheSlot => Status is ReservationStatus.Booked or ReservationStatus.Done;

    public bool Overlaps(TimeOnly start, int durationMin)
    {
        int mine = StartTime.Hour * 60 + StartTime.Minute;
        int theirs = start.Hour * 60 + start.Minute;
        return theirs < mine + DurationMin && mine < theirs + durationMin;
    }
}

public class ReservationService
{
    public int ReservationId { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}

public class Sale
{
    /// <summary>Also the receipt number.</summary>
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public int? StylistId { get; set; }
    public string StylistName { get; set; } = "";

    /// <summary>The stylist's rate when the sale was made, so later rate changes do not rewrite old reports.</summary>
    public decimal CommissionPct { get; set; }
    public int? ReservationId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public int CashierId { get; set; }
    public string CashierName { get; set; } = "";
    public List<SaleItem> Items { get; set; } = [];

    public decimal ServicesAmount => Items.Where(i => i.Kind == ItemKind.Service).Sum(i => i.Amount);
    public decimal ProductsAmount => Items.Where(i => i.Kind == ItemKind.Product).Sum(i => i.Amount);
    public decimal Commission => Math.Round(ServicesAmount * CommissionPct / 100m, 2);
}

public class SaleItem
{
    public int Id { get; set; }
    public int SaleId { get; set; }
    public ItemKind Kind { get; set; }

    /// <summary>Id of the service or product that was sold.</summary>
    public int RefId { get; set; }
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Qty { get; set; }

    public decimal Amount => UnitPrice * Qty;
}

/// <summary>One row per data change (who changed what, with the values before and after) and per login event.</summary>
public class AuditLog
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? UserId { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }

    /// <summary>Links the change to the API call that made it (ApiRequestLog.TraceId).</summary>
    public string TraceId { get; set; } = "";
}

/// <summary>One row per API call: what was asked, what was answered and how long it took.</summary>
public class ApiRequestLog
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TraceId { get; set; } = "";
    public int? UserId { get; set; }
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

/// <summary>
/// A note or a complaint a client sent from the feedback page of the website (the QR code on the counter).
/// The API collects them from the website; the admin reads them in the program.
/// </summary>
public class Feedback
{
    public int Id { get; set; }

    /// <summary>The id the website gave the message. Unique, so a message collected twice is stored once.</summary>
    public string RemoteId { get; set; } = "";
    public FeedbackKind Kind { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Message { get; set; } = "";

    /// <summary>The language the client used on the website: "en" or "ar".</summary>
    public string Language { get; set; } = "en";

    /// <summary>When the client sent it, in the salon's local time.</summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>When it arrived in this database.</summary>
    public DateTime ReceivedAt { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? ReadByName { get; set; }

    public void MarkRead(bool read, DateTime now, string userName)
    {
        if (IsRead == read) return;
        IsRead = read;
        ReadAt = read ? now : null;
        ReadByName = read ? userName : null;
    }
}
