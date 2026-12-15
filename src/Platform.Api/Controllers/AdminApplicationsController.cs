using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Features.Applications;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminApplicationsController : ControllerBase
{
    private readonly IAdminApplicationsService _service;

    public AdminApplicationsController(IAdminApplicationsService service)
    {
        _service = service;
    }

    [HttpGet("posted-jobs")]
    public async Task<ActionResult<IReadOnlyList<PostedJobCardDto>>> ListPostedJobs(CancellationToken ct) =>
        Ok(await _service.ListPostedJobsAsync(ct));

    [HttpGet("jobs/{id:long}/applications")]
    public async Task<ActionResult<JobApplicationsListDto>> ListApplications(
        long id,
        [FromQuery] string? source,
        CancellationToken ct) =>
        Ok(await _service.ListJobApplicationsAsync(id, source, ct));

    [HttpGet("jobs/{id:long}/shortlisted")]
    public async Task<ActionResult<IReadOnlyList<ShortlistedCandidateDto>>> ListShortlisted(long id, CancellationToken ct) =>
        Ok(await _service.ListShortlistedCandidatesAsync(id, ct));

    [HttpGet("applications/{id:long}")]
    public async Task<ActionResult<CandidateDetailDto>> GetCandidateDetails(long id, CancellationToken ct) =>
        Ok(await _service.GetCandidateDetailsAsync(id, ct));

    [HttpGet("applications/{id:long}/resume")]
    public async Task<IActionResult> DownloadResume(long id, CancellationToken ct)
    {
        var doc = await _service.GetApplicationFileAsync(id, isCoverLetter: false, ct);
        return ServeInlinePdf(doc);
    }

    [HttpGet("applications/{id:long}/cover-letter")]
    public async Task<IActionResult> DownloadCoverLetter(long id, CancellationToken ct)
    {
        var doc = await _service.GetApplicationFileAsync(id, isCoverLetter: true, ct);
        return ServeInlinePdf(doc);
    }

    [HttpPost("applications/{id:long}/shortlist")]
    public async Task<ActionResult<CandidateDetailDto>> Shortlist(long id, CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _service.ShortlistAsync(id, actor, ip, ct));
    }

    [HttpPost("applications/{id:long}/reject")]
    public async Task<ActionResult<CandidateDetailDto>> Reject(
        long id,
        [FromBody] RejectApplicationRequest? request,
        CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _service.RejectAsync(id, request?.Note, actor, ip, ct));
    }

    [HttpDelete("applications/{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        await _service.DeleteApplicationAsync(id, actor, ip, ct);
        return NoContent();
    }

    private IActionResult ServeInlinePdf(ApplicationFileDownloadDto doc)
    {
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{Path.GetFileName(doc.FileName)}\"";
        return File(doc.Content, doc.MimeType);
    }
}
