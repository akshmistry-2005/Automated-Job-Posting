using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Platform.Application.Common.Interfaces;
using Platform.Infrastructure.Google;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class GoogleClientsTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-04")]
    [Trait("TestId", "TC-INT-02")]
    public async Task Should_BuildAuthUrlExchangeCodeRefreshTokenAndCreateMeetEvent_When_UsingGoogleHttpClients()
    {
        var capturedUrls = new List<string>();
        var handler = new StubHttpHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            capturedUrls.Add(url);

            if (url == "https://oauth2.googleapis.com/token")
            {
                return JsonResp("{\"access_token\":\"acc-123\",\"refresh_token\":\"ref-456\"}");
            }

            if (url == "https://www.googleapis.com/oauth2/v3/userinfo")
            {
                return JsonResp("{\"email\":\"hr@pravion.example\"}");
            }

            if (url.StartsWith("https://www.googleapis.com/calendar/v3/calendars/primary/events", StringComparison.Ordinal))
            {
                return JsonResp("{\"id\":\"evt-999\",\"hangoutLink\":\"https://meet.google.com/xyz-abcd-efg\"}");
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        using var http = new HttpClient(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Google:ClientId"] = "test-client-id",
                ["Google:ClientSecret"] = "test-client-secret",
                ["Google:RedirectUri"] = "http://localhost:3100/api/v1/admin/settings/google/callback"
            })
            .Build();

        var oauth = new GoogleOAuthClient(config, http);
        var calendar = new GoogleCalendarService(http);

        oauth.IsConfigured.Should().BeTrue();
        var authUrl = oauth.BuildAuthorizationUrl("state-abc");
        authUrl.Should().Contain("https://accounts.google.com/o/oauth2/v2/auth");
        authUrl.Should().Contain("test-client-id");
        authUrl.Should().Contain("calendar.events");

        var tokens = await oauth.ExchangeCodeAsync("code-1");
        tokens.AccountEmail.Should().Be("hr@pravion.example");
        tokens.RefreshToken.Should().Be("ref-456");

        var refreshed = await oauth.RefreshAccessTokenAsync("ref-456");
        refreshed.Should().Be("acc-123");

        var meet = await calendar.CreateMeetEventAsync(
            refreshed,
            new GoogleMeetEventRequest(
                "Interview: Senior .NET (JOB0007)",
                "Batch interview",
                new DateTime(2026, 12, 12, 5, 30, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 12, 6, 15, 0, DateTimeKind.Utc)));

        meet.EventId.Should().Be("evt-999");
        meet.MeetLink.Should().Be("https://meet.google.com/xyz-abcd-efg");
        capturedUrls.Should().Contain(u => u.Contains("conferenceDataVersion=1"));
    }

    private static HttpResponseMessage JsonResp(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
