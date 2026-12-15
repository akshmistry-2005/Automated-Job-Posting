using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Enums;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminPlatformPostingController : ControllerBase
{
    private readonly IPlatformPostingService _service;

    public AdminPlatformPostingController(IPlatformPostingService service)
    {
        _service = service;
    }

    [HttpGet("jobs/{id:long}/platform-posts")]
    public async Task<ActionResult<JobPlatformPostsDto>> GetPlatformPosts(long id, CancellationToken ct) =>
        Ok(await _service.GetJobPlatformPostsAsync(id, ct));

    [HttpPost("jobs/{id:long}/platform-posts/{platform}/mark-posted")]
    public async Task<ActionResult<PlatformPostItemDto>> MarkAsPosted(
        long id,
        JobPlatform platform,
        [FromBody] MarkPlatformPostedRequest? request,
        CancellationToken ct) =>
        Ok(await _service.MarkAsPostedAsync(id, platform, request ?? new MarkPlatformPostedRequest(null), Actor(), Ip(), ct));

    [HttpGet("audit-logs")]
    public async Task<ActionResult<IReadOnlyList<AuditLogItemDto>>> ListAuditLogs(
        [FromQuery] int take = 100,
        CancellationToken ct = default) =>
        Ok(await _service.ListAuditLogsAsync(take, ct));

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
