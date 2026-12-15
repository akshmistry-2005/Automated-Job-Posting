using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Platform.Application.Features.Emails;
using Platform.Application.Features.LinkedIn;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminLinkedInController : ControllerBase
{
    private readonly ILinkedInConnectionService _connectionService;
    private readonly ILinkedInTemplateService _templateService;
    private readonly ILinkedInAutoPostService _autoPostService;
    private readonly string _portalOrigin;

    public AdminLinkedInController(
        ILinkedInConnectionService connectionService,
        ILinkedInTemplateService templateService,
        ILinkedInAutoPostService autoPostService,
        IConfiguration configuration)
    {
        _connectionService = connectionService;
        _templateService = templateService;
        _autoPostService = autoPostService;
        _portalOrigin = (configuration["Cors:PortalOrigin"] ?? "http://localhost:4300").TrimEnd('/');
    }

    [HttpGet("settings/linkedin")]
    public async Task<ActionResult<LinkedInConnectionStatusDto>> GetStatus(CancellationToken ct) =>
        Ok(await _connectionService.GetStatusAsync(ct));

    [HttpGet("settings/linkedin/connect")]
    public async Task<ActionResult<LinkedInConnectUrlDto>> Connect(CancellationToken ct) =>
        Ok(await _connectionService.CreateConnectUrlAsync(Actor(), Ip(), ct));

    [AllowAnonymous]
    [HttpGet("settings/linkedin/callback")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        [FromQuery(Name = "error_description")] string? errorDescription,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            var msg = string.IsNullOrWhiteSpace(errorDescription) ? error : $"{error}: {errorDescription}";
            return Redirect($"{_portalOrigin}/setup?tab=linkedin&linkedinError={Uri.EscapeDataString(msg)}");
        }

        try
        {
            await _connectionService.HandleCallbackAsync(code ?? string.Empty, state ?? string.Empty, ct);
            return Redirect($"{_portalOrigin}/setup?tab=linkedin&linkedin=connected");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Redirect($"{_portalOrigin}/setup?tab=linkedin&linkedinError={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [HttpDelete("settings/linkedin")]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        await _connectionService.DisconnectAsync(Actor(), Ip(), ct);
        return NoContent();
    }

    [HttpGet("linkedin/placeholders")]
    public ActionResult<IReadOnlyList<PlaceholderInfoDto>> GetPlaceholders() =>
        Ok(_templateService.GetPlaceholders());

    [HttpGet("linkedin/template")]
    public async Task<ActionResult<LinkedInPostTemplateDto>> GetTemplate(CancellationToken ct) =>
        Ok(await _templateService.GetTemplateAsync(ct));

    [HttpPut("linkedin/template")]
    public async Task<ActionResult<LinkedInPostTemplateDto>> UpdateTemplate(
        [FromBody] UpdateLinkedInTemplateRequest request,
        CancellationToken ct) =>
        Ok(await _templateService.UpdateTemplateAsync(request, Actor(), Ip(), ct));

    [HttpPost("linkedin/template/preview")]
    public async Task<ActionResult<PreviewLinkedInTemplateResultDto>> PreviewTemplate(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PreviewLinkedInTemplateRequest? draft,
        CancellationToken ct) =>
        Ok(await _templateService.PreviewWithSampleAsync(draft, ct));

    [HttpGet("jobs/{id:long}/linkedin/image")]
    public async Task<IActionResult> GetJobImage(long id, CancellationToken ct)
    {
        var pngBytes = await _templateService.RenderJobImagePngAsync(id, ct);
        return File(pngBytes, "image/png");
    }

    [HttpPost("jobs/{id:long}/linkedin/publish")]
    public async Task<ActionResult<LinkedInPublishJobResultDto>> PublishJob(long id, CancellationToken ct) =>
        Ok(await _autoPostService.PublishJobNowAsync(id, Actor(), Ip(), ct));

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
