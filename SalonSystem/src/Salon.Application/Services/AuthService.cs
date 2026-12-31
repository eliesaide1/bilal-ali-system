using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

public partial class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens, ICurrentUser current, IClock clock)
{
    // Verified when the username does not exist, so a wrong username takes as long as a wrong password.
    private static string? _dummyHash;

    [GeneratedRegex("^[a-z0-9._-]{3,40}$")]
    private static partial Regex UsernamePattern();

    public async Task<AuthStatusDto> StatusAsync(CancellationToken ct) => new(!await db.Users.AnyAsync(ct));

    /// <summary>Creates the first admin. Works only while there are no users at all.</summary>
    public async Task<AuthResultDto> SetupAsync(SetupRequest request, CancellationToken ct)
    {
        string name = Check.Text(request.Name, "Name", 80, required: true);
        string username = NormalizeUsername(request.Username);
        string password = ValidatePassword(request.Password);

        await using var tx = await db.BeginTransactionAsync(ct);
        await db.LockAsync("setup", ct);
        if (await db.Users.AnyAsync(ct)) throw AppException.Forbidden("SetupDone");

        var user = new User { Name = name, Username = username, PasswordHash = hasher.Hash(password), Role = UserRole.Admin, CreatedAt = clock.Now };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        db.AuditLogs.Add(LoginEvent("Setup", user, username));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Result(user);
    }

    public async Task<AuthResultDto> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        string username = Check.Text(request.Username, "Username", 40, required: true).ToLowerInvariant();
        string password = request.Password ?? "";

        // One login attempt per username at a time, so the wrong-attempt counter cannot be raced.
        await using var tx = await db.BeginTransactionAsync(ct);
        await db.LockAsync("login:" + username, ct);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username && u.IsActive, ct);
        if (user is null)
        {
            hasher.Verify(password, _dummyHash ??= hasher.Hash(Guid.NewGuid().ToString()));
            throw AppException.Unauthorized("WrongLogin");
        }
        if (user.IsLockedOut(clock.Now)) throw AppException.TooManyRequests("TooManyAttempts");

        if (!hasher.Verify(password, user.PasswordHash))
        {
            user.RegisterFailedLogin(clock.Now);
            db.AuditLogs.Add(LoginEvent(user.IsLockedOut(clock.Now) ? "Lockout" : "LoginFailed", user, username));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            throw AppException.Unauthorized("WrongLogin");
        }

        user.RegisterSuccessfulLogin();
        db.AuditLogs.Add(LoginEvent("Login", user, username));
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Result(user);
    }

    /// <summary>
    /// Called on every API request: the login token only stays valid while the user is active
    /// and nothing important (password, role) changed since it was issued.
    /// </summary>
    public async Task<User?> FindSessionUserAsync(int userId, string securityStamp, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);
        return user is not null && user.SecurityStamp == securityStamp ? user : null;
    }

    public static string NormalizeUsername(string? value)
    {
        string username = Check.Text(value, "Username", 40, required: true).ToLowerInvariant();
        if (!UsernamePattern().IsMatch(username)) throw AppException.BadRequest("UsernameFormat");
        return username;
    }

    public static string ValidatePassword(string? value)
    {
        string password = value ?? "";
        if (password.Length is < 8 or > 200) throw AppException.BadRequest("PasswordLength");
        return password;
    }

    public static UserDto ToDto(User u) => new() { Id = u.Id, Name = u.Name, Username = u.Username, Role = u.Role, IsActive = u.IsActive };

    private AuthResultDto Result(User user)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new AuthResultDto(token, expiresAt, ToDto(user));
    }

    private AuditLog LoginEvent(string action, User user, string username) => new()
    {
        CreatedAt = DateTime.Now,
        UserId = user.Id,
        UserName = user.Name,
        Action = action,
        EntityName = nameof(User),
        EntityId = user.Id.ToString(),
        NewValues = $"{{\"Username\":\"{username}\"}}",
        TraceId = current.TraceId,
    };
}
