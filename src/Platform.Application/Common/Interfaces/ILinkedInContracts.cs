namespace Platform.Application.Common.Interfaces;

public sealed record LinkedInOAuthTokenResult(
    string MemberId,
    string DisplayName,
    string? AccountEmail,
    string AccessToken,
    string? RefreshToken,
    DateTime AccessTokenExpiresAt);

public sealed record LinkedInPostPublishResult(string PostUrn, string PostUrl);

public interface ILinkedInOAuthClient
{
    bool IsConfigured { get; }
    string BuildAuthorizationUrl(string state);
    Task<LinkedInOAuthTokenResult> ExchangeCodeAsync(string code, CancellationToken ct = default);
    Task<LinkedInOAuthTokenResult?> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default);
}

public interface ILinkedInPostClient
{
    Task<LinkedInPostPublishResult> PublishImagePostAsync(
        string accessToken,
        string memberId,
        string commentary,
        byte[] imagePngBytes,
        string altText,
        CancellationToken ct = default);
}

public interface ISvgImageRenderer
{
    byte[] RenderSvgToPng(string svgContent);
}
