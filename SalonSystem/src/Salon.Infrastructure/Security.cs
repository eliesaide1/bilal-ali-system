using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Salon.Application;
using Salon.Domain;

namespace Salon.Infrastructure;

/// <summary>PBKDF2-SHA256 with a random salt per password. Stored as "pbkdf2-sha256$iterations$salt$hash".</summary>
public class PasswordHasher : IPasswordHasher
{
    private const string Scheme = "pbkdf2-sha256";
    private const int Iterations = 600_000;

    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Scheme}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string stored)
    {
        string[] parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != Scheme || !int.TryParse(parts[1], out int iterations)) return false;
        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public class JwtSettings
{
    public const string Issuer = "SalonSystem";

    /// <summary>The secret that signs login tokens. At least 32 characters.</summary>
    public string Key { get; set; } = "";
    public int Hours { get; set; } = 12;

    public SymmetricSecurityKey SigningKey() => new(Encoding.UTF8.GetBytes(Key));
}

/// <summary>Issues the signed token the desktop app sends with every request.</summary>
public class JwtTokenService(JwtSettings settings) : ITokenService
{
    public const string StampClaim = "stamp";

    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        DateTime expires = DateTime.UtcNow.AddHours(settings.Hours);
        string token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtSettings.Issuer,
            Audience = JwtSettings.Issuer,
            Expires = expires,
            SigningCredentials = new SigningCredentials(settings.SigningKey(), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["name"] = user.Name,
                ["role"] = user.Role.ToString(),
                [StampClaim] = user.SecurityStamp,
            },
        });
        return (token, expires.ToLocalTime());
    }
}

public class SystemClock : IClock
{
    public DateTime Now
    {
        get
        {
            DateTime now = DateTime.Now;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Unspecified);
        }
    }
}
