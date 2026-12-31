using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Salon.Application;

namespace Salon.Infrastructure;

/// <summary>Section "Feedback" of the API's appsettings.json.</summary>
public class FeedbackSettings
{
    /// <summary>The website, for example https://bilalalisalon.com</summary>
    public string Url { get; set; } = "";

    /// <summary>The same value as the FEEDBACK_KEY secret of the website. Empty = feedback is not collected.</summary>
    public string Key { get; set; } = "";

    /// <summary>How often the website is asked for new feedback.</summary>
    public int PollSeconds { get; set; } = 30;
}

/// <summary>Collects the feedback waiting on the website (its /api/feedback endpoints).</summary>
public sealed class WebsiteFeedbackInbox : IFeedbackInbox, IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient? _http;

    public WebsiteFeedbackInbox(FeedbackSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Key) || !Uri.TryCreate(settings.Url.Trim().TrimEnd('/') + "/", UriKind.Absolute, out Uri? address)) return;

        // The key travels with every request: never over plain http, except to a test server on this machine.
        if (address.Scheme != Uri.UriSchemeHttps && !(address.Scheme == Uri.UriSchemeHttp && address.IsLoopback)) return;

        _http = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
        {
            BaseAddress = address,
            Timeout = TimeSpan.FromSeconds(20),
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.Key.Trim());
    }

    public bool IsConfigured => _http is not null;

    public async Task<FeedbackBatch> FetchAsync(string since, CancellationToken ct)
    {
        using var response = await _http!.GetAsync("api/feedback/pending?since=" + Uri.EscapeDataString(since), ct);
        EnsureAccepted(response);
        var answer = await response.Content.ReadFromJsonAsync<PendingAnswer>(Json, ct)
            ?? throw new InvalidOperationException("The website sent an empty answer.");
        return new FeedbackBatch(answer.Changed, answer.Marker ?? "", answer.Items ?? [], answer.More);
    }

    public async Task AcknowledgeAsync(IReadOnlyCollection<string> ids, CancellationToken ct)
    {
        foreach (string[] chunk in ids.Chunk(100))
        {
            using var response = await _http!.PostAsJsonAsync("api/feedback/ack", new { ids = chunk }, Json, ct);
            EnsureAccepted(response);
        }
    }

    private static void EnsureAccepted(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        throw new HttpRequestException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "The website refused the key. Feedback:Key must equal the website's FEEDBACK_KEY secret.",
            HttpStatusCode.ServiceUnavailable => "The website has no FEEDBACK_KEY secret yet.",
            HttpStatusCode.NotFound => "The website has no feedback service at this address (Feedback:Url).",
            _ => $"The website answered with an error ({(int)response.StatusCode}).",
        });
    }

    public void Dispose() => _http?.Dispose();

    private sealed record PendingAnswer(bool Changed, string? Marker, List<IncomingFeedback>? Items, bool More);
}
