using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Salon.Api;
using Salon.Application;
using Salon.Application.Services;
using Salon.Contracts;
using Salon.Infrastructure;

// The content root is the folder of the .exe, so appsettings.json is found however the API is started
// (double-click, Windows service, started by the desktop app...).
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddWindowsService(options => options.ServiceName = "Salon System API");

// Settings of this one machine (its SQL Server instance...). The file is optional and not kept in git.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

string connectionString = builder.Configuration.GetConnectionString("Salon")
    ?? throw new InvalidOperationException("ConnectionStrings:Salon is missing in appsettings.json");

var jwt = new JwtSettings
{
    Key = ResolveJwtKey(builder.Configuration["Jwt:Key"]),
    Hours = builder.Configuration.GetValue("Jwt:Hours", 12),
};

builder.Services.AddApplication();
// Where the notes and complaints from the website's feedback page are collected from.
var feedback = builder.Configuration.GetSection("Feedback").Get<FeedbackSettings>() ?? new FeedbackSettings();

builder.Services.AddInfrastructure(connectionString, jwt, feedback, builder.Configuration.GetValue("Database:CompatibilityLevel", 0));
builder.Services.AddHostedService<FeedbackSyncWorker>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // Unreadable JSON, a wrong date... answered in the same shape as every other error.
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ErrorResponse(Messages.Format("InvalidRequest", context.HttpContext.Language()), context.HttpContext.TraceId()));
    });

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = JwtSettings.Issuer,
            ValidAudience = JwtSettings.Issuer,
            IssuerSigningKey = jwt.SigningKey(),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        options.Events = new JwtBearerEvents
        {
            // A token stops working as soon as the user is disabled or their password or role changes.
            OnTokenValidated = async context =>
            {
                var auth = context.HttpContext.RequestServices.GetRequiredService<AuthService>();
                string? stamp = context.Principal?.FindFirst(JwtTokenService.StampClaim)?.Value;
                if (!int.TryParse(context.Principal?.FindFirst("sub")?.Value, out int userId) || stamp is null
                    || await auth.FindSessionUserAsync(userId, stamp, context.HttpContext.RequestAborted) is null)
                {
                    context.Fail("The session has ended");
                }
            },
            OnChallenge = context =>
            {
                context.HandleResponse();
                return context.HttpContext.WriteErrorAsync(StatusCodes.Status401Unauthorized, "PleaseLogin");
            },
            OnForbidden = context => context.HttpContext.WriteErrorAsync(StatusCodes.Status403Forbidden, "AdminOnly"),
        };
    });

// Every endpoint needs a logged-in user unless it says [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallback(context => context.WriteErrorAsync(StatusCodes.Status404NotFound, "NotFound")).AllowAnonymous();

app.Run();

// Uses the key from appsettings.json when there is one. Otherwise a random key is created on the first
// start and kept in App_Data/jwt.key, so no installation ever runs with a well-known default secret.
static string ResolveJwtKey(string? configured)
{
    if (!string.IsNullOrWhiteSpace(configured))
    {
        if (configured.Length < 32) throw new InvalidOperationException("Jwt:Key in appsettings.json must be at least 32 characters (or empty to generate one).");
        return configured;
    }
    string file = Path.Combine(AppContext.BaseDirectory, "App_Data", "jwt.key");
    if (File.Exists(file) && File.ReadAllText(file).Trim() is { Length: >= 32 } existing) return existing;
    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
    string created = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    File.WriteAllText(file, created);
    return created;
}
