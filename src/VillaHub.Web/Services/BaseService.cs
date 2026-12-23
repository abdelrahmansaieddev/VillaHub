using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VillaHub.Web.Configuration;
using VillaHub.Web.Models.Api;

namespace VillaHub.Web.Services;

public class BaseService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BaseService(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ApiSettings> apiSettings)
    {
        _httpClient = httpClientFactory.CreateClient("VillaHubApi");
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession? Session => _httpContextAccessor.HttpContext?.Session;

    protected string? GetSessionValue(string key) => Session?.GetString(key);

    protected void SetSessionValue(string key, string value) => Session?.SetString(key, value);

    protected void StoreAuthSession(AuthResponse auth)
    {
        if (auth.User is null)
        {
            return;
        }

        SetSessionValue(SessionKeys.AccessToken, auth.AccessToken);
        SetSessionValue(SessionKeys.RefreshToken, auth.RefreshToken);
        SetSessionValue(SessionKeys.ExpiresAtUtc, auth.ExpiresAtUtc.ToString("O"));
        SetSessionValue(SessionKeys.UserId, auth.User.Id.ToString());
        SetSessionValue(SessionKeys.UserName, auth.User.FullName);
        SetSessionValue(SessionKeys.UserEmail, auth.User.Email);
        SetSessionValue(SessionKeys.UserRole, auth.User.Role);
    }

    protected void ClearAuthSession()
    {
        if (Session is null)
        {
            return;
        }

        Session.Remove(SessionKeys.AccessToken);
        Session.Remove(SessionKeys.RefreshToken);
        Session.Remove(SessionKeys.ExpiresAtUtc);
        Session.Remove(SessionKeys.UserId);
        Session.Remove(SessionKeys.UserName);
        Session.Remove(SessionKeys.UserEmail);
        Session.Remove(SessionKeys.UserRole);
    }

    protected Task<ApiResponse<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, url, null, includeAuth: true, allowRefresh: true, cancellationToken: cancellationToken);

    protected Task<ApiResponse<T>> PostAsync<T>(string url, object? body = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, url, body, includeAuth: true, allowRefresh: true, cancellationToken: cancellationToken);

    protected Task<ApiResponse<T>> PutAsync<T>(string url, object body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Put, url, body, includeAuth: true, allowRefresh: true, cancellationToken: cancellationToken);

    protected Task<ApiResponse<T>> PostAnonymousAsync<T>(string url, object? body = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, url, body, includeAuth: false, allowRefresh: false, cancellationToken: cancellationToken);

    private async Task<ApiResponse<T>> SendAsync<T>(
        HttpMethod method,
        string url,
        object? body,
        bool includeAuth,
        bool allowRefresh,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = CreateRequest(method, url, body);
            if (includeAuth)
            {
                var token = GetSessionValue(SessionKeys.AccessToken);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && allowRefresh)
            {
                if (await TryRefreshTokenAsync(cancellationToken))
                {
                    return await SendAsync<T>(method, url, body, includeAuth, allowRefresh: false, cancellationToken: cancellationToken);
                }

                ClearAuthSession();
            }

            return await DeserializeAsync<T>(response, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failure<T>("The API request timed out. Please try again.");
        }
        catch (HttpRequestException)
        {
            return Failure<T>("Could not reach the VillaHub API. Make sure the API is running.");
        }
        catch (Exception)
        {
            return Failure<T>("Unexpected error while contacting the VillaHub API.");
        }
    }

    private async Task<bool> TryRefreshTokenAsync(CancellationToken cancellationToken)
    {
        var refreshToken = GetSessionValue(SessionKeys.RefreshToken);
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return false;
        }

        try
        {
            using var request = CreateRequest(HttpMethod.Post, "/api/auth/refresh", new RefreshTokenRequest
            {
                RefreshToken = refreshToken
            });
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            var payload = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions, cancellationToken);
            if (payload is null || !payload.Success || payload.Data is null)
            {
                return false;
            }

            StoreAuthSession(payload.Data);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }

        return request;
    }

    private static async Task<ApiResponse<T>> DeserializeAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(content))
        {
            return response.IsSuccessStatusCode
                ? new ApiResponse<T> { Success = true }
                : Failure<T>($"API request failed with status {(int)response.StatusCode}.");
        }

        try
        {
            var payload = JsonSerializer.Deserialize<ApiResponse<T>>(content, JsonOptions);
            if (payload is not null)
            {
                return payload;
            }
        }
        catch (JsonException)
        {
            // Fall through to a readable failure below.
        }

        return Failure<T>($"Unexpected response from the API (status {(int)response.StatusCode}).");
    }

    protected static ApiResponse<T> Failure<T>(string message, IEnumerable<string>? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors?.ToList() ?? new List<string>()
    };

    protected static string BuildQuery(string path, params (string Key, string? Value)[] values)
    {
        var parts = values
            .Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value!.Trim())}")
            .ToList();

        return parts.Count == 0 ? path : $"{path}?{string.Join("&", parts)}";
    }
}
