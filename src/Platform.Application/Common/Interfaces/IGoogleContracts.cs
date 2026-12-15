namespace Platform.Application.Common.Interfaces;

public sealed record GoogleOAuthTokenResult(string AccountEmail, string AccessToken, string? RefreshToken);

public sealed record GoogleMeetEventRequest(
    string Summary,
    string Description,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc);

public sealed record GoogleMeetCreationResult(string EventId, string MeetLink);

public interface IGoogleOAuthClient
{
    bool IsConfigured { get; }
    string BuildAuthorizationUrl(string state, bool forceConsent = true);
    Task<GoogleOAuthTokenResult> ExchangeCodeAsync(string code, CancellationToken ct = default);
    Task<string> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default);
}

public interface IGoogleCalendarService
{
    Task<GoogleMeetCreationResult> CreateMeetEventAsync(
        string accessToken,
        GoogleMeetEventRequest request,
        CancellationToken ct = default);
}
