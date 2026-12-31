using Salon.Application;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Api;

/// <summary>Reads the logged-in user from the token of the current request.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private HttpContext? Context => accessor.HttpContext;

    public int? UserId => int.TryParse(Context?.User.FindFirst("sub")?.Value, out int id) ? id : null;
    public string UserName => Context?.User.FindFirst("name")?.Value ?? "";
    public bool IsAdmin => Context?.User.IsInRole(nameof(UserRole.Admin)) ?? false;
    public string TraceId => Context?.TraceId() ?? "";
}

public static class HttpContextExtensions
{
    private const string TraceKey = "Salon.TraceId";

    public static string TraceId(this HttpContext context) => context.Items[TraceKey] as string ?? "";

    public static void SetTraceId(this HttpContext context, string traceId) => context.Items[TraceKey] = traceId;

    /// <summary>"ar" when the client asked for Arabic (Accept-Language header), otherwise "en".</summary>
    public static string Language(this HttpContext context) =>
        context.Request.Headers.AcceptLanguage.ToString().StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";

    public static Task WriteErrorAsync(this HttpContext context, int status, string messageKey, params object[] args)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ErrorResponse(Messages.Format(messageKey, context.Language(), args), context.TraceId()));
    }
}
