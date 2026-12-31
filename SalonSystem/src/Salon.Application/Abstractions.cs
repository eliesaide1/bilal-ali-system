using Microsoft.EntityFrameworkCore;
using Salon.Domain;

namespace Salon.Application;

/// <summary>The database as the use cases see it. Implemented by the Infrastructure layer.</summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Stylist> Stylists { get; }
    DbSet<Service> Services { get; }
    DbSet<Product> Products { get; }
    DbSet<Client> Clients { get; }
    DbSet<Reservation> Reservations { get; }
    DbSet<Sale> Sales { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<ApiRequestLog> ApiRequestLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task<IAppTransaction> BeginTransactionAsync(CancellationToken ct = default);

    /// <summary>
    /// Makes every other caller asking for the same name wait until the current transaction ends.
    /// Used where "check, then write" must not be run by two people at once.
    /// </summary>
    Task LockAsync(string name, CancellationToken ct = default);
}

public interface IAppTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) Create(User user);
}

/// <summary>Who is making the current API call.</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    string UserName { get; }
    bool IsAdmin { get; }

    /// <summary>Identifies the current API call in both log tables.</summary>
    string TraceId { get; }
}

public interface IClock
{
    /// <summary>The salon's local time, without fractions of a second.</summary>
    DateTime Now { get; }
}

public static class CurrentUserExtensions
{
    public static void RequireAdmin(this ICurrentUser user)
    {
        if (!user.IsAdmin) throw AppException.Forbidden("AdminOnly");
    }

    public static int RequireUserId(this ICurrentUser user) => user.UserId ?? throw AppException.Unauthorized("PleaseLogin");
}
