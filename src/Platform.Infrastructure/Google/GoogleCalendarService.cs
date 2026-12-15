using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Common;
using Platform.Domain.Exceptions;

namespace Platform.Infrastructure.Google;

public sealed class GoogleCalendarService : IGoogleCalendarService
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly HttpClient _http;

    public GoogleCalendarService(HttpClient? httpClient = null)
    {
        _http = httpClient ?? SharedHttpClient;
    }

    public async Task<GoogleMeetCreationResult> CreateMeetEventAsync(
        string accessToken,
        GoogleMeetEventRequest request,
        CancellationToken ct = default)
    {
        var startIst = new DateTimeOffset(DateTime.SpecifyKind(request.StartsAtUtc, DateTimeKind.Utc)).ToOffset(IstTimeHelper.IstOffset);
        var endIst = new DateTimeOffset(DateTime.SpecifyKind(request.EndsAtUtc, DateTimeKind.Utc)).ToOffset(IstTimeHelper.IstOffset);

        var payload = new
        {
            summary = request.Summary,
            description = request.Description,
            start = new
            {
                dateTime = startIst.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                timeZone = "Asia/Kolkata"
            },
            end = new
            {
                dateTime = endIst.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                timeZone = "Asia/Kolkata"
            },
            conferenceData = new
            {
                createRequest = new
                {
                    requestId = Guid.NewGuid().ToString("N"),
                    conferenceSolutionKey = new { type = "hangoutsMeet" }
                }
            }
        };

        using var req = new HttpRequestMessage(
            HttpMethod.Post,
            "https://www.googleapis.com/calendar/v3/calendars/primary/events?conferenceDataVersion=1&sendUpdates=none");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Content = JsonContent.Create(payload);

        using var resp = await _http.SendAsync(req, ct);
        var json = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            throw new DomainException(
                "GOOGLE_CALENDAR_ERROR",
                $"Google Calendar API returned HTTP {(int)resp.StatusCode}.",
                409);
        }

        using var doc = JsonDocument.Parse(json);
        var eventId = doc.RootElement.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
        var meetLink = doc.RootElement.TryGetProperty("hangoutLink", out var hl) ? hl.GetString() : null;

        if (string.IsNullOrWhiteSpace(meetLink) &&
            doc.RootElement.TryGetProperty("conferenceData", out var conf) &&
            conf.TryGetProperty("entryPoints", out var eps) &&
            eps.ValueKind == JsonValueKind.Array)
        {
            foreach (var ep in eps.EnumerateArray())
            {
                if (ep.TryGetProperty("entryPointType", out var pt) &&
                    pt.GetString() == "video" &&
                    ep.TryGetProperty("uri", out var uriEl))
                {
                    meetLink = uriEl.GetString();
                    break;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(meetLink))
        {
            throw new DomainException(
                "GOOGLE_MEET_MISSING",
                "Google Calendar created an event without a Meet link.",
                409);
        }

        return new GoogleMeetCreationResult(eventId, meetLink);
    }
}
