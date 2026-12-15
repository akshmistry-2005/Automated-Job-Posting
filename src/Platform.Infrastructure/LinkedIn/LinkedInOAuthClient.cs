using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Exceptions;

namespace Platform.Infrastructure.LinkedIn;

public sealed class LinkedInOAuthClient : ILinkedInOAuthClient
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };

    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _redirectUri;
    private readonly IClock _clock;
    private readonly HttpClient _http;

    public LinkedInOAuthClient(IConfiguration configuration, IClock clock, HttpClient? httpClient = null)
    {
        _clientId = configuration["LinkedIn:ClientId"]?.Trim() ?? string.Empty;
        _clientSecret = configuration["LinkedIn:ClientSecret"]?.Trim() ?? string.Empty;
        var configuredRedirect = configuration["LinkedIn:RedirectUri"]?.Trim();
        _redirectUri = string.IsNullOrWhiteSpace(configuredRedirect)
            ? "http://localhost:3100/api/v1/admin/settings/linkedin/callback"
            : configuredRedirect;
        _clock = clock;
        _http = httpClient ?? SharedHttpClient;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_clientId)
        && !string.IsNullOrWhiteSpace(_clientSecret)
        && !_clientId.StartsWith("REPLACE_", StringComparison.Ordinal)
        && !_clientSecret.StartsWith("REPLACE_", StringComparison.Ordinal);

    public string BuildAuthorizationUrl(string state)
    {
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = _clientId,
            ["redirect_uri"] = _redirectUri,
            ["state"] = state,
            ["scope"] = "openid profile email w_member_social"
        };

        var qs = string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        return $"https://www.linkedin.com/oauth/v2/authorization?{qs}";
    }

    public async Task<LinkedInOAuthTokenResult> ExchangeCodeAsync(string code, CancellationToken ct = default)
    {
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _redirectUri,
            ["client_id"] = _clientId,
            ["client_secret"] = _clientSecret
        });

        using var tokenResp = await _http.PostAsync("https://www.linkedin.com/oauth/v2/accessToken", body, ct);
        var tokenJson = await tokenResp.Content.ReadAsStringAsync(ct);
        if (!tokenResp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "LINKEDIN_OAUTH_ERROR",
                $"LinkedIn token exchange failed ({(int)tokenResp.StatusCode}).",
                409);
        }

        using var doc = JsonDocument.Parse(tokenJson);
        var root = doc.RootElement;
        var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var refreshToken = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;
        var expiresIn = root.TryGetProperty("expires_in", out var ei) && ei.TryGetInt64(out var sec) ? sec : 5184000L;

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new DomainException("LINKEDIN_OAUTH_ERROR", "LinkedIn token response did not include an access token.", 409);
        }

        using var userReq = new HttpRequestMessage(HttpMethod.Get, "https://api.linkedin.com/v2/userinfo");
        userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var userResp = await _http.SendAsync(userReq, ct);
        var userJson = await userResp.Content.ReadAsStringAsync(ct);
        if (!userResp.IsSuccessStatusCode)
        {
            throw new DomainException("LINKEDIN_OAUTH_ERROR", "Failed to read connected LinkedIn profile.", 409);
        }

        using var userDoc = JsonDocument.Parse(userJson);
        var userRoot = userDoc.RootElement;
        var memberId = userRoot.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
        if (string.IsNullOrWhiteSpace(memberId))
        {
            throw new DomainException("LINKEDIN_OAUTH_ERROR", "LinkedIn profile did not include a member ID.", 409);
        }

        var displayName = userRoot.TryGetProperty("name", out var nm) ? nm.GetString() : null;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            var first = userRoot.TryGetProperty("given_name", out var gn) ? gn.GetString() : string.Empty;
            var last = userRoot.TryGetProperty("family_name", out var fn) ? fn.GetString() : string.Empty;
            displayName = $"{first} {last}".Trim();
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = "LinkedIn Member";
        }

        var email = userRoot.TryGetProperty("email", out var em) ? em.GetString() : null;

        return new LinkedInOAuthTokenResult(
            memberId,
            displayName,
            string.IsNullOrWhiteSpace(email) ? null : email,
            accessToken,
            string.IsNullOrWhiteSpace(refreshToken) ? null : refreshToken,
            _clock.UtcNow.AddSeconds(expiresIn));
    }

    public async Task<LinkedInOAuthTokenResult?> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _clientId,
            ["client_secret"] = _clientSecret
        });

        using var tokenResp = await _http.PostAsync("https://www.linkedin.com/oauth/v2/accessToken", body, ct);
        if (!tokenResp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "LINKEDIN_RECONNECT_REQUIRED",
                "LinkedIn authorization expired or was revoked. Reconnect LinkedIn in Setup.",
                409);
        }

        var tokenJson = await tokenResp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(tokenJson);
        var root = doc.RootElement;
        var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var nextRefresh = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : refreshToken;
        var expiresIn = root.TryGetProperty("expires_in", out var ei) && ei.TryGetInt64(out var sec) ? sec : 5184000L;

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new DomainException("LINKEDIN_RECONNECT_REQUIRED", "LinkedIn did not return a refreshed access token.", 409);
        }

        return new LinkedInOAuthTokenResult(
            string.Empty,
            string.Empty,
            null,
            accessToken,
            nextRefresh,
            _clock.UtcNow.AddSeconds(expiresIn));
    }
}
