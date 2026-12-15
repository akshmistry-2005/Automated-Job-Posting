using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Exceptions;

namespace Platform.Infrastructure.Google;

public sealed class GoogleOAuthClient : IGoogleOAuthClient
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };

    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _redirectUri;
    private readonly HttpClient _http;

    public GoogleOAuthClient(IConfiguration configuration, HttpClient? httpClient = null)
    {
        _clientId = configuration["Google:ClientId"]?.Trim() ?? string.Empty;
        _clientSecret = configuration["Google:ClientSecret"]?.Trim() ?? string.Empty;
        _redirectUri = configuration["Google:RedirectUri"]?.Trim()
            ?? "http://localhost:3100/api/v1/admin/settings/google/callback";
        _http = httpClient ?? SharedHttpClient;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_clientId)
        && !string.IsNullOrWhiteSpace(_clientSecret)
        && !_clientSecret.StartsWith("REPLACE_", StringComparison.Ordinal);

    public string BuildAuthorizationUrl(string state, bool forceConsent = true)
    {
        var query = new Dictionary<string, string>
        {
            ["client_id"] = _clientId,
            ["redirect_uri"] = _redirectUri,
            ["response_type"] = "code",
            ["scope"] = "https://www.googleapis.com/auth/calendar.events https://www.googleapis.com/auth/userinfo.email",
            ["access_type"] = "offline",
            ["include_granted_scopes"] = "true",
            ["state"] = state
        };

        if (forceConsent)
        {
            query["prompt"] = "consent";
        }

        var qs = string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        return $"https://accounts.google.com/o/oauth2/v2/auth?{qs}";
    }

    public async Task<GoogleOAuthTokenResult> ExchangeCodeAsync(string code, CancellationToken ct = default)
    {
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = _clientId,
            ["client_secret"] = _clientSecret,
            ["redirect_uri"] = _redirectUri,
            ["grant_type"] = "authorization_code"
        });

        using var tokenResp = await _http.PostAsync("https://oauth2.googleapis.com/token", body, ct);
        var tokenJson = await tokenResp.Content.ReadAsStringAsync(ct);
        if (!tokenResp.IsSuccessStatusCode)
        {
            throw new DomainException("GOOGLE_OAUTH_ERROR", $"Google token exchange failed ({(int)tokenResp.StatusCode}).", 409);
        }

        using var doc = JsonDocument.Parse(tokenJson);
        var accessToken = doc.RootElement.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var refreshToken = doc.RootElement.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new DomainException("GOOGLE_OAUTH_ERROR", "Google token response did not include an access token.", 409);
        }

        using var userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/userinfo");
        userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var userResp = await _http.SendAsync(userReq, ct);
        var userJson = await userResp.Content.ReadAsStringAsync(ct);
        if (!userResp.IsSuccessStatusCode)
        {
            throw new DomainException("GOOGLE_OAUTH_ERROR", "Failed to read connected Google account profile.", 409);
        }

        using var userDoc = JsonDocument.Parse(userJson);
        var email = userDoc.RootElement.TryGetProperty("email", out var em) ? em.GetString() : null;
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("GOOGLE_OAUTH_ERROR", "Google profile did not include an email address.", 409);
        }

        return new GoogleOAuthTokenResult(email, accessToken, refreshToken);
    }

    public async Task<string> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["refresh_token"] = refreshToken,
            ["client_id"] = _clientId,
            ["client_secret"] = _clientSecret,
            ["grant_type"] = "refresh_token"
        });

        using var tokenResp = await _http.PostAsync("https://oauth2.googleapis.com/token", body, ct);
        var tokenJson = await tokenResp.Content.ReadAsStringAsync(ct);
        if (!tokenResp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "GOOGLE_RECONNECT_REQUIRED",
                "Google authorization expired or was revoked. Reconnect Google in Setup.",
                409);
        }

        using var doc = JsonDocument.Parse(tokenJson);
        var accessToken = doc.RootElement.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new DomainException("GOOGLE_RECONNECT_REQUIRED", "Google did not return an access token.", 409);
        }

        return accessToken;
    }
}
