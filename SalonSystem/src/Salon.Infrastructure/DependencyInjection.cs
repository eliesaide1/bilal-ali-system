using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Salon.Application;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure;

public static class DependencyInjection
{
    /// <param name="compatibilityLevel">
    /// 0 lets Entity Framework assume a current SQL Server. For an old server set its level
    /// (120 = SQL Server 2014, 130 = 2016...), so only SQL that the server understands is generated.
    /// </param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, JwtSettings jwt, FeedbackSettings feedback, int compatibilityLevel = 0)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString, sql =>
        {
            if (compatibilityLevel > 0) sql.UseCompatibilityLevel(compatibilityLevel);
        }));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton(jwt);
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(feedback);
        services.AddSingleton<IFeedbackInbox, WebsiteFeedbackInbox>();
        return services;
    }
}
