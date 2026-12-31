using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using Salon.Application;
using Salon.Domain;

namespace Salon.Infrastructure.Persistence;

/// <summary>
/// The SQL Server database. The tables themselves are created by Database/createDatabase.sql;
/// this class only describes how the entities map onto them.
/// Every save also writes one AuditLogs row per changed record.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Stylist> Stylists => Set<Stylist>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<Feedback> Feedback => Set<Feedback>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ApiRequestLog> ApiRequestLogs => Set<ApiRequestLog>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        model.Entity<Stylist>(e =>
        {
            e.ToTable("Stylists");
            e.Property(s => s.CommissionPct).HasPrecision(5, 2);
        });

        model.Entity<Service>(e =>
        {
            e.ToTable("Services");
            e.Property(s => s.Price).HasPrecision(18, 2);
        });

        model.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.Property(p => p.Price).HasPrecision(18, 2);
            e.Property(p => p.Cost).HasPrecision(18, 2);
            e.Property(p => p.RowVersion).IsRowVersion();
        });

        model.Entity<Client>().ToTable("Clients");

        model.Entity<Reservation>(e =>
        {
            e.ToTable("Reservations");
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(r => r.Stylist).WithMany().HasForeignKey(r => r.StylistId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Client).WithMany().HasForeignKey(r => r.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(r => r.Services).WithOne().HasForeignKey(s => s.ReservationId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ReservationService>(e =>
        {
            e.ToTable("ReservationServices");
            e.HasKey(s => new { s.ReservationId, s.ServiceId });
            e.HasOne(s => s.Service).WithMany().HasForeignKey(s => s.ServiceId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Sale>(e =>
        {
            e.ToTable("Sales");
            e.Property(s => s.PaymentMethod).HasConversion<string>().HasMaxLength(20);
            e.Property(s => s.CommissionPct).HasPrecision(5, 2);
            e.Property(s => s.Subtotal).HasPrecision(18, 2);
            e.Property(s => s.Discount).HasPrecision(18, 2);
            e.Property(s => s.Total).HasPrecision(18, 2);
            e.HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SaleId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SaleItem>(e =>
        {
            e.ToTable("SaleItems");
            e.Property(i => i.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);
        });

        model.Entity<Feedback>(e =>
        {
            e.ToTable("Feedback");
            e.Property(f => f.Kind).HasConversion<string>().HasMaxLength(20);
        });

        model.Entity<AuditLog>().ToTable("AuditLogs");
        model.Entity<ApiRequestLog>().ToTable("ApiRequestLogs");
    }

    // ---------- transactions ----------

    public async Task<IAppTransaction> BeginTransactionAsync(CancellationToken ct = default) =>
        new AppTransaction(await Database.BeginTransactionAsync(ct));

    public async Task LockAsync(string name, CancellationToken ct = default)
    {
        // An application lock owned by the transaction: released automatically on commit or rollback.
        await Database.ExecuteSqlInterpolatedAsync(
            $"""
             DECLARE @result INT;
             EXEC @result = sp_getapplock @Resource = {name}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
             IF @result < 0 THROW 51000, 'The system is busy. Please try again.', 1;
             """, ct);
    }

    private sealed class AppTransaction(IDbContextTransaction inner) : IAppTransaction
    {
        public Task CommitAsync(CancellationToken ct = default) => inner.CommitAsync(ct);
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }

    // ---------- audit log ----------

    // Housekeeping columns that would only add noise to the audit log.
    private static readonly HashSet<string> NotAudited = [nameof(User.FailedLogins), nameof(User.LockoutUntil), nameof(User.SecurityStamp), nameof(Product.RowVersion)];
    private static readonly HashSet<string> Masked = [nameof(User.PasswordHash)];
    private static readonly JsonSerializerOptions AuditJson = new() { Converters = { new JsonStringEnumConverter() } };

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        ChangeTracker.DetectChanges();
        var changes = ChangeTracker.Entries()
            .Where(e => e.Entity is not (AuditLog or ApiRequestLog))
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => new PendingAudit(e, e.State, e.State == EntityState.Added ? null : Values(e, original: true)))
            .ToList();
        if (changes.Count == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);

        // The change and its audit rows are saved together or not at all.
        var ownTransaction = Database.CurrentTransaction is null ? await Database.BeginTransactionAsync(ct) : null;
        try
        {
            // Modified values must be read before the save resets the change tracking.
            foreach (var change in changes.Where(c => c.State == EntityState.Modified)) change.NewValues = Values(change.Entry, original: false);

            int saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);

            foreach (var change in changes)
            {
                // New records only know their generated id after the save.
                if (change.State == EntityState.Added) change.NewValues = Values(change.Entry, original: false, all: true);
                if (change.State == EntityState.Modified && change.NewValues!.Count == 0) continue;

                Set<AuditLog>().Add(new AuditLog
                {
                    CreatedAt = DateTime.Now,
                    UserId = currentUser.UserId,
                    UserName = currentUser.UserName,
                    Action = change.State switch { EntityState.Added => "Insert", EntityState.Deleted => "Delete", _ => "Update" },
                    EntityName = change.Entry.Metadata.ClrType.Name,
                    EntityId = string.Join(",", change.Entry.Metadata.FindPrimaryKey()!.Properties.Select(p => change.Entry.Property(p.Name).CurrentValue)),
                    OldValues = change.OldValues is { Count: > 0 } ? JsonSerializer.Serialize(change.OldValues, AuditJson) : null,
                    NewValues = change.State == EntityState.Deleted ? null : JsonSerializer.Serialize(change.NewValues, AuditJson),
                    TraceId = currentUser.TraceId,
                });
            }
            await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
            if (ownTransaction is not null) await ownTransaction.CommitAsync(ct);
            return saved;
        }
        finally
        {
            if (ownTransaction is not null) await ownTransaction.DisposeAsync();
        }
    }

    /// <summary>The audited columns of a record: for an update only the ones that changed, otherwise all of them.</summary>
    private static Dictionary<string, object?> Values(EntityEntry entry, bool original, bool all = false)
    {
        bool onlyChanged = entry.State == EntityState.Modified && !all;
        var values = new Dictionary<string, object?>();
        foreach (var property in entry.Properties)
        {
            string name = property.Metadata.Name;
            if (NotAudited.Contains(name) || (onlyChanged && !property.IsModified)) continue;
            object? value = original ? property.OriginalValue : property.CurrentValue;
            values[name] = Masked.Contains(name) ? "***" : value;
        }
        return values;
    }

    private sealed class PendingAudit(EntityEntry entry, EntityState state, Dictionary<string, object?>? oldValues)
    {
        public EntityEntry Entry { get; } = entry;
        public EntityState State { get; } = state;
        public Dictionary<string, object?>? OldValues { get; } = oldValues;
        public Dictionary<string, object?>? NewValues { get; set; }
    }
}
