using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Exceptions;

namespace Platform.Infrastructure.LinkedIn;

public sealed partial class LinkedInPostClient : ILinkedInPostClient
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    [GeneratedRegex(@"https?://[^\s]+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"([\\|{}\[\]()<>@*~_])", RegexOptions.Compiled)]
    private static partial Regex LittleTextSpecialCharsRegex();

    private readonly string _apiVersion;
    private readonly HttpClient _http;

    public LinkedInPostClient(IConfiguration configuration, HttpClient? httpClient = null)
    {
        var configuredVersion = configuration["LinkedIn:ApiVersion"]?.Trim();
        _apiVersion = string.IsNullOrWhiteSpace(configuredVersion) ? "202610" : configuredVersion;
        _http = httpClient ?? SharedHttpClient;
    }

    public async Task<LinkedInPostPublishResult> PublishImagePostAsync(
        string accessToken,
        string memberId,
        string commentary,
        byte[] imagePngBytes,
        string altText,
        CancellationToken ct = default)
    {
        var authorUrn = $"urn:li:person:{memberId}";

        // 1. Initialize image upload
        var initPayload = JsonSerializer.Serialize(new
        {
            initializeUploadRequest = new { owner = authorUrn }
        });

        using var initReq = CreateRestRequest(HttpMethod.Post, "https://api.linkedin.com/rest/images?action=initializeUpload", accessToken);
        initReq.Content = new StringContent(initPayload, Encoding.UTF8, "application/json");
        using var initResp = await _http.SendAsync(initReq, ct);
        var initBody = await initResp.Content.ReadAsStringAsync(ct);
        if (!initResp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "LINKEDIN_API_ERROR",
                $"LinkedIn image upload init failed ({(int)initResp.StatusCode}): {Truncate(initBody, 300)}",
                502);
        }

        using var initDoc = JsonDocument.Parse(initBody);
        var val = initDoc.RootElement.GetProperty("value");
        var uploadUrl = val.GetProperty("uploadUrl").GetString();
        var imageUrn = val.GetProperty("image").GetString();
        if (string.IsNullOrWhiteSpace(uploadUrl) || string.IsNullOrWhiteSpace(imageUrn))
        {
            throw new DomainException("LINKEDIN_API_ERROR", "LinkedIn initializeUpload response was missing uploadUrl or image URN.", 502);
        }

        // 2. Upload PNG binary to signed URL
        using var uploadReq = new HttpRequestMessage(HttpMethod.Put, uploadUrl);
        uploadReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        uploadReq.Content = new ByteArrayContent(imagePngBytes);
        uploadReq.Content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using var uploadResp = await _http.SendAsync(uploadReq, ct);
        if (!uploadResp.IsSuccessStatusCode)
        {
            var err = await uploadResp.Content.ReadAsStringAsync(ct);
            throw new DomainException(
                "LINKEDIN_API_ERROR",
                $"LinkedIn binary image upload failed ({(int)uploadResp.StatusCode}): {Truncate(err, 300)}",
                502);
        }

        // 3. Create published post with commentary + image URN
        var escapedCommentary = EscapeLittleText(commentary);
        var postPayload = JsonSerializer.Serialize(new
        {
            author = authorUrn,
            commentary = escapedCommentary,
            visibility = "PUBLIC",
            distribution = new
            {
                feedDistribution = "MAIN_FEED",
                targetEntities = Array.Empty<object>(),
                thirdPartyDistributionChannels = Array.Empty<object>()
            },
            content = new
            {
                media = new
                {
                    id = imageUrn,
                    altText = string.IsNullOrWhiteSpace(altText) ? "Job Opening" : altText
                }
            },
            lifecycleState = "PUBLISHED",
            isReshareDisabledByAuthor = false
        });

        using var postReq = CreateRestRequest(HttpMethod.Post, "https://api.linkedin.com/rest/posts", accessToken);
        postReq.Content = new StringContent(postPayload, Encoding.UTF8, "application/json");
        using var postResp = await _http.SendAsync(postReq, ct);
        var postBody = await postResp.Content.ReadAsStringAsync(ct);
        if (!postResp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "LINKEDIN_API_ERROR",
                $"LinkedIn post creation failed ({(int)postResp.StatusCode}): {Truncate(postBody, 300)}",
                502);
        }

        var postUrn = postResp.Headers.TryGetValues("x-restli-id", out var restliValues)
            ? restliValues.FirstOrDefault()
            : null;
        if (string.IsNullOrWhiteSpace(postUrn) && postResp.Headers.TryGetValues("X-LinkedIn-Id", out var liValues))
        {
            postUrn = liValues.FirstOrDefault();
        }

        postUrn = string.IsNullOrWhiteSpace(postUrn) ? imageUrn : postUrn;
        var postUrl = postUrn.StartsWith("urn:li:", StringComparison.Ordinal)
            ? $"https://www.linkedin.com/feed/update/{postUrn}"
            : "https://www.linkedin.com/feed/";

        return new LinkedInPostPublishResult(postUrn, postUrl);
    }

    private HttpRequestMessage CreateRestRequest(HttpMethod method, string url, string accessToken)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Headers.TryAddWithoutValidation("X-Restli-Protocol-Version", "2.0.0");
        req.Headers.TryAddWithoutValidation("Linkedin-Version", _apiVersion);
        return req;
    }

    public static string EscapeLittleText(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length + 16);
        var lastIndex = 0;
        foreach (Match match in UrlRegex().Matches(input))
        {
            if (match.Index > lastIndex)
            {
                var segment = input[lastIndex..match.Index];
                sb.Append(LittleTextSpecialCharsRegex().Replace(segment, @"\$1"));
            }

            sb.Append(match.Value);
            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < input.Length)
        {
            sb.Append(LittleTextSpecialCharsRegex().Replace(input[lastIndex..], @"\$1"));
        }

        return sb.ToString();
    }

    private static string Truncate(string input, int maxLen) =>
        input.Length <= maxLen ? input : input[..maxLen];
}
