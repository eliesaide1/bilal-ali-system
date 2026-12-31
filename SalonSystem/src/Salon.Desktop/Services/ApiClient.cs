using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Salon.Contracts;
using Salon.Domain;

namespace Salon.Desktop.Services;

/// <summary>An error to show to the user, already in their language.</summary>
public class ApiException(string message, int status) : Exception(message)
{
    public int Status { get; } = status;
}

/// <summary>The one place that talks to the API.</summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly HttpClient _http;
    private string? _token;

    public ApiClient(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(30) };
    }

    public UserDto? User { get; private set; }
    public bool IsAdmin => User?.Role == UserRole.Admin;

    /// <summary>Raised when the server no longer accepts the login (expired, disabled, password changed).</summary>
    public event Action? SessionExpired;

    public void SignIn(AuthResultDto result)
    {
        _token = result.Token;
        User = result.User;
    }

    public void SignOut()
    {
        _token = null;
        User = null;
    }

    public Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path, null);
    public Task<T> PostAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Post, path, body);
    public Task<T> PutAsync<T>(string path, object body) => SendAsync<T>(HttpMethod.Put, path, body);
    public Task PostAsync(string path, object body) => SendAsync<object?>(HttpMethod.Post, path, body);

    /// <summary>True when the API answers at all. Used at start-up, before anyone is logged in.</summary>
    public async Task<bool> IsReachableAsync(TimeSpan timeout)
    {
        try
        {
            using var cancel = new CancellationTokenSource(timeout);
            using var response = await _http.GetAsync("api/auth/status", cancel.Token);
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            return false;
        }
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, "api/" + path.TrimStart('/'));
        request.Headers.AcceptLanguage.ParseAdd(Loc.Instance.Language);
        if (_token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            throw new ApiException(Loc.T("networkError"), 0);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0) return default!;
                return (await response.Content.ReadFromJsonAsync<T>(Json))!;
            }

            string message = Loc.T("requestFailed", (int)response.StatusCode);
            try
            {
                var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Json);
                if (!string.IsNullOrWhiteSpace(error?.Error)) message = error.Error;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                // Not one of our error answers (a proxy page, for example): the generic message is used.
            }

            // A rejected login is an ordinary error; a rejected session means going back to the login window.
            if (response.StatusCode == HttpStatusCode.Unauthorized && _token is not null)
            {
                SignOut();
                SessionExpired?.Invoke();
            }
            throw new ApiException(message, (int)response.StatusCode);
        }
    }
}
