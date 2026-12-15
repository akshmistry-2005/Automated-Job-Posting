using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Features.Interviews;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin/settings/google")]
public sealed class AdminGoogleController : ControllerBase
{
    private readonly IGoogleConnectionService _googleService;
    private readonly string _portalOrigin;

    public AdminGoogleController(IGoogleConnectionService googleService, IConfiguration configuration)
    {
        _googleService = googleService;
        _portalOrigin = (configuration["Cors:PortalOrigin"] ?? "http://localhost:4300").TrimEnd('/');
    }

    [HttpGet]
    public async Task<ActionResult<GoogleConnectionStatusDto>> GetStatus(CancellationToken ct) =>
        Ok(await _googleService.GetStatusAsync(ct));

    [HttpGet("connect")]
    public async Task<ActionResult<GoogleConnectUrlDto>> Connect(CancellationToken ct) =>
        Ok(await _googleService.CreateConnectUrlAsync(Actor(), Ip(), ct));

    [AllowAnonymous]
    [HttpGet("callback")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            return Redirect($"{_portalOrigin}/setup?tab=google&googleError={Uri.EscapeDataString(error)}");
        }

        try
        {
            await _googleService.HandleCallbackAsync(code ?? string.Empty, state ?? string.Empty, ct);
            return Redirect($"{_portalOrigin}/setup?tab=google&google=connected");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Redirect($"{_portalOrigin}/setup?tab=google&googleError={Uri.EscapeDataString(ex.Message)}");
        }
    }

    [HttpDelete]
    public async Task<IActionResult> Disconnect(CancellationToken ct)
    {
        await _googleService.DisconnectAsync(Actor(), Ip(), ct);
        return NoContent();
    }

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
