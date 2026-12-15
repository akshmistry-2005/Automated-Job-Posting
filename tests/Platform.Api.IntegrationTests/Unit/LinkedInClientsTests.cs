using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.LinkedIn;
using Platform.Infrastructure.LinkedIn;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class LinkedInClientsTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_responder(request));
    }

    private static HttpResponseMessage JsonResp(string json, HttpStatusCode code = HttpStatusCode.OK, string? restliId = null)
    {
        var msg = new HttpResponseMessage(code)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrEmpty(restliId))
        {
            msg.Headers.TryAddWithoutValidation("x-restli-id", restliId);
        }

        return msg;
    }

    [Fact]
    [Trait("Level", "Unit")]
    public void Should_RenderValidPngBytes_When_RenderingLinkedInCardSvg()
    {
        var renderer = new LinkedInTemplateRenderer();
        var svgRenderer = new SvgImageRenderer();
        var svgTpl = LinkedInTemplateRenderer.BuildSvgFromVisualConfig(LinkedInTemplateRenderer.DefaultVisualConfig());
        var values = LinkedInTemplateRenderer.BuildSampleValues(null);
        var svg = renderer.RenderSvg(svgTpl, values);

        var png = svgRenderer.RenderSvgToPng(svg);

        png.Length.Should().BeGreaterThan(1000);
        png[0].Should().Be(0x89);
        png[1].Should().Be(0x50); // P
        png[2].Should().Be(0x4E); // N
        png[3].Should().Be(0x47); // G
    }

    [Fact]
    [Trait("Level", "Unit")]
    public async Task Should_BuildAuthUrlExchangeCodeAndPublishImagePost_When_UsingLinkedInHttpClients()
    {
        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url == "https://www.linkedin.com/oauth/v2/accessToken")
            {
                return JsonResp("{\"access_token\":\"li-acc-1\",\"expires_in\":5184000,\"refresh_token\":\"li-ref-1\"}");
            }

            if (url == "https://api.linkedin.com/v2/userinfo")
            {
                return JsonResp("{\"sub\":\"member-99\",\"name\":\"Aksh Mistry\",\"email\":\"akshmistry00@gmail.com\"}");
            }

            if (url == "https://api.linkedin.com/rest/images?action=initializeUpload")
            {
                return JsonResp("{\"value\":{\"uploadUrl\":\"https://upload.linkedin.test/put-here\",\"image\":\"urn:li:image:123\"}}");
            }

            if (url == "https://upload.linkedin.test/put-here" && req.Method == HttpMethod.Put)
            {
                return new HttpResponseMessage(HttpStatusCode.Created);
            }

            if (url == "https://api.linkedin.com/rest/posts" && req.Method == HttpMethod.Post)
            {
                var bodyText = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
                bodyText.Should().Contain(@"\\(JOB0001\\)");
                bodyText.Should().Contain("http://localhost:4000/careers/JOB0001/apply?src=linkedin");
                return JsonResp("{}", HttpStatusCode.Created, "urn:li:share:777");
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        using var http = new HttpClient(handler);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LinkedIn:ClientId"] = "li-client-id",
                ["LinkedIn:ClientSecret"] = "li-client-secret",
                ["LinkedIn:RedirectUri"] = "http://localhost:3100/api/v1/admin/settings/linkedin/callback",
                ["LinkedIn:ApiVersion"] = "202610"
            })
            .Build();
        var clock = Substitute.For<IClock>();
        clock.UtcNow.Returns(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc));

        var oauth = new LinkedInOAuthClient(config, clock, http);
        var postClient = new LinkedInPostClient(config, http);

        oauth.IsConfigured.Should().BeTrue();
        var authUrl = oauth.BuildAuthorizationUrl("state-1");
        authUrl.Should().Contain("https://www.linkedin.com/oauth/v2/authorization");
        authUrl.Should().Contain("w_member_social");

        var tokens = await oauth.ExchangeCodeAsync("code-1");
        tokens.MemberId.Should().Be("member-99");
        tokens.DisplayName.Should().Be("Aksh Mistry");
        tokens.AccountEmail.Should().Be("akshmistry00@gmail.com");

        var postResult = await postClient.PublishImagePostAsync(
            tokens.AccessToken,
            tokens.MemberId,
            "We're hiring! Pravion is looking for Dev (JOB0001). Apply here: http://localhost:4000/careers/JOB0001/apply?src=linkedin",
            [0x89, 0x50, 0x4E, 0x47],
            "Job Card");

        postResult.PostUrn.Should().Be("urn:li:share:777");
        postResult.PostUrl.Should().Be("https://www.linkedin.com/feed/update/urn:li:share:777");
    }
}
