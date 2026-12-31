using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Features;
using Salon.Application;
using Salon.Contracts;
using Salon.Domain;
using Salon.Infrastructure.Persistence;

namespace Salon.Api;

/// <summary>
/// Writes one ApiRequestLogs row for every API call: who called what, the request body,
/// the response body, the status code and the execution time in milliseconds.
/// The time is also returned to the caller in the X-Execution-Time-Ms header.
/// </summary>
public partial class RequestLoggingMiddleware(RequestDelegate next, IServiceScopeFactory scopes, IConfiguration configuration, ILogger<RequestLoggingMiddleware> logger)
{
    private readonly int _maxBody = configuration.GetValue("RequestLog:MaxBodyLength", 20000);

    // Passwords and login tokens never reach the log table.
    [GeneratedRegex("\"(password|token)\"\\s*:\\s*\"(?:[^\"\\\\]|\\\\.)*\"", RegexOptions.IgnoreCase)]
    private static partial Regex Secrets();

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        string traceId = Guid.NewGuid().ToString("N");
        context.SetTraceId(traceId);
        context.Response.Headers["X-Trace-Id"] = traceId;
        var timer = Stopwatch.StartNew();

        string? requestBody = await ReadRequestBodyAsync(context);

        // The response is collected in memory first, so it can be both logged and sent.
        Stream clientStream = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            timer.Stop();
            context.Response.Headers["X-Execution-Time-Ms"] = timer.ElapsedMilliseconds.ToString();
            string? responseBody = buffer.Length == 0 ? null : Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
            context.Response.Body = clientStream;
            buffer.Position = 0;
            if (!context.RequestAborted.IsCancellationRequested) await buffer.CopyToAsync(clientStream);

            // The log pages would otherwise store copies of the log inside the log.
            if (context.Request.Path.StartsWithSegments("/api/logs") && context.Response.StatusCode < 400) responseBody = "[log listing omitted]";

            // The program asks "any new feedback?" once a minute for as long as an admin has it open.
            // Those answers are not kept: they would bury every real call in the log. A failed one is kept.
            bool heartbeat = HttpMethods.IsGet(context.Request.Method) && context.Request.Path.Equals("/api/feedback/summary") && context.Response.StatusCode < 400;
            if (!heartbeat) await SaveAsync(context, traceId, (int)timer.ElapsedMilliseconds, requestBody, responseBody);
        }
    }

    private static async Task<string?> ReadRequestBodyAsync(HttpContext context)
    {
        // Not Content-Length: a body sent in chunks (as .NET clients do) has no length header.
        if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody != true) return null;
        HttpRequest request = context.Request;
        request.EnableBuffering();
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        string body = await reader.ReadToEndAsync();
        request.Body.Position = 0;
        return body.Length == 0 ? null : body;
    }

    private async Task SaveAsync(HttpContext context, string traceId, int durationMs, string? requestBody, string? responseBody)
    {
        try
        {
            // A separate database session: the one used by the request may hold changes that were rejected.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = scope.ServiceProvider.GetRequiredService<ICurrentUser>();
            db.ApiRequestLogs.Add(new ApiRequestLog
            {
                CreatedAt = DateTime.Now,
                TraceId = traceId,
                UserId = user.UserId,
                UserName = user.UserName,
                Method = context.Request.Method,
                Path = Limit(context.Request.Path.Value ?? "", 300)!,
                QueryString = Limit(context.Request.QueryString.Value ?? "", 1000)!,
                StatusCode = context.Response.StatusCode,
                DurationMs = durationMs,
                RequestBody = Limit(Mask(requestBody), _maxBody),
                ResponseBody = Limit(Mask(responseBody), _maxBody),
                IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "",
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Logging must never break the call itself.
            logger.LogError(ex, "Could not write the API request log");
        }
    }

    private static string? Mask(string? text) => text is null ? null : Secrets().Replace(text, m => $"\"{m.Groups[1].Value}\":\"***\"");

    private static string? Limit(string? text, int max) => text is null || text.Length <= max ? text : text[..max] + "…[truncated]";
}

/// <summary>Turns exceptions into JSON error answers in the caller's language.</summary>
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            context.Response.StatusCode = ex.Status;
            await context.Response.WriteAsJsonAsync(new ErrorResponse(ex.Localize(context.Language()), context.TraceId()));
        }
        catch (Exception) when (context.RequestAborted.IsCancellationRequested)
        {
            // The caller went away (the cancelled database call surfaces as an error); there is nobody to answer.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in {Method} {Path} (trace {TraceId})", context.Request.Method, context.Request.Path, context.TraceId());
            if (!context.Response.HasStarted) await context.WriteErrorAsync(StatusCodes.Status500InternalServerError, "ServerError");
        }
    }
}
