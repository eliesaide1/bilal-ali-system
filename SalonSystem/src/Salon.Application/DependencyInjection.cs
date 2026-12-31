using Microsoft.Extensions.DependencyInjection;
using Salon.Application.Services;

namespace Salon.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<UsersService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<ReservationsService>();
        services.AddScoped<SalesService>();
        services.AddScoped<ReportsService>();
        services.AddScoped<LogsService>();
        services.AddScoped<FeedbackService>();
        services.AddSingleton<FeedbackSyncState>();
        return services;
    }
}
