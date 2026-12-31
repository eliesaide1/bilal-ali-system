using Microsoft.EntityFrameworkCore;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Application.Services;

/// <summary>Admin only: the people who can log in.</summary>
public class UsersService(IAppDbContext db, IPasswordHasher hasher, ICurrentUser current, IClock clock)
{
    public async Task<List<UserDto>> ListAsync(CancellationToken ct)
    {
        current.RequireAdmin();
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Name).ToListAsync(ct);
        return users.Select(AuthService.ToDto).ToList();
    }

    public async Task<UserDto> CreateAsync(SaveUserRequest request, CancellationToken ct)
    {
        current.RequireAdmin();
        var user = new User
        {
            Name = Check.Text(request.Name, "Name", 80, required: true),
            Username = AuthService.NormalizeUsername(request.Username),
            PasswordHash = hasher.Hash(AuthService.ValidatePassword(request.Password)),
            Role = ValidRole(request.Role),
            IsActive = true,
            CreatedAt = clock.Now,
        };
        await EnsureUsernameFreeAsync(user.Username, null, ct);
        db.Users.Add(user);
        await SaveAsync(ct);
        return AuthService.ToDto(user);
    }

    public async Task<UserDto> UpdateAsync(int id, SaveUserRequest request, CancellationToken ct)
    {
        current.RequireAdmin();
        string name = Check.Text(request.Name, "Name", 80, required: true);
        string username = AuthService.NormalizeUsername(request.Username);
        UserRole role = ValidRole(request.Role);
        string? password = string.IsNullOrEmpty(request.Password) ? null : AuthService.ValidatePassword(request.Password);

        // An admin cannot lock themselves out, so there is always at least one working admin.
        if (id == current.UserId && (!request.IsActive || role != UserRole.Admin)) throw AppException.BadRequest("SelfDemote");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw AppException.NotFound("UserNotFound");
        await EnsureUsernameFreeAsync(username, id, ct);

        // Any of these changes ends the user's existing sessions.
        if (password is not null || user.Role != role || user.IsActive != request.IsActive) user.RenewSecurityStamp();

        user.Name = name;
        user.Username = username;
        user.Role = role;
        user.IsActive = request.IsActive;
        if (password is not null)
        {
            user.PasswordHash = hasher.Hash(password);
            user.RegisterSuccessfulLogin(); // also clears a lockout
        }
        await SaveAsync(ct);
        return AuthService.ToDto(user);
    }

    private static UserRole ValidRole(UserRole role) => Enum.IsDefined(role) ? role : UserRole.Staff;

    private async Task EnsureUsernameFreeAsync(string username, int? exceptId, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Username == username && u.Id != exceptId, ct)) throw AppException.Conflict("UsernameTaken");
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The unique index on Username caught two people saving the same name together.
            throw AppException.Conflict("UsernameTaken");
        }
    }
}
