using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Common.Models;
using Platform.Application.Features.Jobs;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin/jobs")]
public sealed class AdminJobsController : ControllerBase
{
    private readonly IJobService _jobService;
    private readonly IValidator<CreateOrUpdateJobRequest> _validator;

    public AdminJobsController(IJobService jobService, IValidator<CreateOrUpdateJobRequest> validator)
    {
        _jobService = jobService;
        _validator = validator;
    }

    [HttpGet("next-id")]
    public async Task<ActionResult<NextJobIdDto>> GetNextId(CancellationToken ct) =>
        Ok(await _jobService.GetNextJobIdAsync(ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JobSummaryAdminDto>>> List(CancellationToken ct) =>
        Ok(await _jobService.ListJobsAsync(ct));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<JobDetailAdminDto>> GetById(long id, CancellationToken ct) =>
        Ok(await _jobService.GetJobAsync(id, ct));

    [HttpGet("{id:long}/preview")]
    public async Task<ActionResult<JobDetailAdminDto>> Preview(long id, CancellationToken ct) =>
        Ok(await _jobService.GetJobAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<JobDetailAdminDto>> CreateDraft(
        [FromBody] CreateOrUpdateJobRequest request,
        CancellationToken ct)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var created = await _jobService.CreateDraftAsync(request, actor, ip, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<JobDetailAdminDto>> Update(
        long id,
        [FromBody] CreateOrUpdateJobRequest request,
        CancellationToken ct)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _jobService.UpdateJobAsync(id, request, actor, ip, ct));
    }

    [HttpPost("{id:long}/confirm")]
    public async Task<ActionResult<JobDetailAdminDto>> Confirm(long id, CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _jobService.ConfirmJobAsync(id, actor, ip, ct));
    }

    [HttpPost("{id:long}/close")]
    public async Task<ActionResult<JobDetailAdminDto>> Close(long id, CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _jobService.CloseJobAsync(id, actor, ip, ct));
    }

    private static ApiErrorResponse ToValidationError(FluentValidation.Results.ValidationResult validation)
    {
        var fields = validation.Errors
            .GroupBy(e => string.IsNullOrEmpty(e.PropertyName) ? "request" : char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ApiErrorResponse(new ApiErrorDetail("VALIDATION_ERROR", "One or more validation errors occurred.", fields));
    }
}
