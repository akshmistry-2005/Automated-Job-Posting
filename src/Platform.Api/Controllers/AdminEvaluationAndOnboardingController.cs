using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Common.Models;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Domain.Enums;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminEvaluationAndOnboardingController : ControllerBase
{
    private readonly IEvaluationService _evaluationService;
    private readonly IOnboardingService _onboardingService;

    public AdminEvaluationAndOnboardingController(
        IEvaluationService evaluationService,
        IOnboardingService onboardingService)
    {
        _evaluationService = evaluationService;
        _onboardingService = onboardingService;
    }

    [HttpGet("evaluation/jobs")]
    public async Task<ActionResult<IReadOnlyList<EvaluationJobCardDto>>> ListEvaluationJobs(CancellationToken ct) =>
        Ok(await _evaluationService.ListEvaluationJobsAsync(ct));

    [HttpGet("jobs/{id:long}/evaluation")]
    public async Task<ActionResult<EvaluationJobDetailDto>> GetJobEvaluation(long id, CancellationToken ct) =>
        Ok(await _evaluationService.GetJobEvaluationAsync(id, ct));

    [HttpPut("applications/{id:long}/evaluation")]
    public async Task<ActionResult<EvaluationCandidateDto>> SaveEvaluationNotes(
        long id,
        [FromBody] SaveEvaluationNotesRequest request,
        CancellationToken ct) =>
        Ok(await _evaluationService.SaveEvaluationNotesAsync(id, request, Actor(), Ip(), ct));

    [HttpPost("applications/{id:long}/hire/preview")]
    public async Task<ActionResult<PreviewOfferResultDto>> PreviewOffer(
        long id,
        [FromBody] PreviewOfferRequest request,
        CancellationToken ct) =>
        Ok(await _evaluationService.PreviewOfferAsync(id, request, ct));

    [HttpPost("applications/{id:long}/hire")]
    public async Task<ActionResult<HireResultDto>> Hire(
        long id,
        [FromBody] HireRequest request,
        CancellationToken ct) =>
        Ok(await _evaluationService.HireAsync(id, request, Actor(), Ip(), ct));

    [HttpGet("onboarding")]
    public async Task<ActionResult<IReadOnlyList<OnboardingCaseListItemDto>>> ListOnboarding(CancellationToken ct) =>
        Ok(await _onboardingService.ListCasesAsync(ct));

    [HttpGet("onboarding/{id:long}")]
    public async Task<ActionResult<OnboardingCaseDetailDto>> GetOnboardingDetail(long id, CancellationToken ct) =>
        Ok(await _onboardingService.GetCaseDetailAsync(id, ct));

    [HttpPost("onboarding/{id:long}/documents/{type}/files")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<OnboardingDocumentDto>> UploadDocumentFile(
        long id,
        OnboardingDocType type,
        IFormFile? file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(new ApiErrorDetail("VALIDATION_ERROR", "Document file is required.")));
        }

        await using var stream = file.OpenReadStream();
        var updated = await _onboardingService.UploadDocumentFileAsync(
            id,
            type,
            new OnboardingFileUploadInput(file.FileName, file.ContentType, stream),
            Actor(),
            Ip(),
            ct);

        return Ok(updated);
    }

    [HttpPut("onboarding/{id:long}/documents/{type}/status")]
    public async Task<ActionResult<OnboardingDocumentDto>> UpdateDocumentStatus(
        long id,
        OnboardingDocType type,
        [FromBody] UpdateOnboardingDocStatusRequest request,
        CancellationToken ct) =>
        Ok(await _onboardingService.UpdateDocumentStatusAsync(id, type, request, Actor(), Ip(), ct));

    [HttpGet("onboarding/{id:long}/files/{fileId:long}")]
    public async Task<IActionResult> DownloadOnboardingFile(long id, long fileId, CancellationToken ct)
    {
        var doc = await _onboardingService.DownloadFileAsync(id, fileId, ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{Path.GetFileName(doc.FileName)}\"";
        return File(doc.Content, doc.MimeType);
    }

    [HttpPost("onboarding/{id:long}/complete")]
    public async Task<ActionResult<OnboardingCaseDetailDto>> CompleteOnboarding(long id, CancellationToken ct) =>
        Ok(await _onboardingService.CompleteCaseAsync(id, Actor(), Ip(), ct));

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
