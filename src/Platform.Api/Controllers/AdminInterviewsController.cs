using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Features.Interviews;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminInterviewsController : ControllerBase
{
    private readonly IInterviewService _interviewService;

    public AdminInterviewsController(IInterviewService interviewService)
    {
        _interviewService = interviewService;
    }

    [HttpPost("jobs/{id:long}/interviews/preview")]
    public async Task<ActionResult<PreviewInterviewResultDto>> Preview(
        long id,
        [FromBody] PreviewInterviewEmailRequest request,
        CancellationToken ct) =>
        Ok(await _interviewService.PreviewInterviewEmailAsync(id, request, ct));

    [HttpPost("jobs/{id:long}/interviews")]
    public async Task<ActionResult<ScheduleInterviewResultDto>> Schedule(
        long id,
        [FromBody] ScheduleInterviewRequest request,
        CancellationToken ct)
    {
        var result = await _interviewService.ScheduleInterviewAsync(id, request, Actor(), Ip(), ct);
        return Accepted(result);
    }

    [HttpGet("interviews")]
    public async Task<ActionResult<IReadOnlyList<InterviewScheduleItemDto>>> ListSchedule(CancellationToken ct) =>
        Ok(await _interviewService.ListScheduleAsync(ct));

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
