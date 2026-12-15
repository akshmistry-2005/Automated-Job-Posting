using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Api.Cors;
using Platform.Application.Features.Public;

namespace Platform.Api.Controllers;

[ApiController]
[AllowAnonymous]
[EnableCors(PublicTenantCorsPolicyProvider.PolicyName)]
[Route("api/v1/public/jobs/{jobId}/applications")]
public sealed class PublicApplyController : ControllerBase
{
    private readonly IPublicApplyService _applyService;

    public PublicApplyController(IPublicApplyService applyService)
    {
        _applyService = applyService;
    }

    [HttpPost]
    [RequestSizeLimit(15 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<PublicApplyResultDto>> Apply(
        string jobId,
        [FromForm] PublicApplyForm form,
        CancellationToken ct = default)
    {
        decimal? exp = null;
        if (!string.IsNullOrWhiteSpace(form.TotalExperienceYears)
            && decimal.TryParse(form.TotalExperienceYears.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedExp))
        {
            exp = parsedExp;
        }

        Stream? resumeStream = form.Resume?.OpenReadStream();
        Stream? coverStream = form.CoverLetter?.OpenReadStream();

        try
        {
            var command = new PublicApplyCommand(
                jobId,
                form.FullName,
                form.Email,
                exp,
                form.Skills,
                form.ConsentAccepted,
                !string.IsNullOrWhiteSpace(form.UtmSource) ? form.UtmSource : form.Src,
                form.UtmMedium,
                form.UtmCampaign,
                form.WebsiteHoneypot,
                form.Resume is null ? null : new PublicApplyFileInput(form.Resume.FileName, form.Resume.ContentType, resumeStream!),
                form.CoverLetter is null ? null : new PublicApplyFileInput(form.CoverLetter.FileName, form.CoverLetter.ContentType, coverStream!),
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

            var result = await _applyService.ApplyAsync(command, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        finally
        {
            if (resumeStream is not null) await resumeStream.DisposeAsync();
            if (coverStream is not null) await coverStream.DisposeAsync();
        }
    }

    public sealed class PublicApplyForm
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? TotalExperienceYears { get; set; }
        public string? Skills { get; set; }
        public string? ConsentAccepted { get; set; }
        public string? Src { get; set; }
        public string? UtmSource { get; set; }
        public string? UtmMedium { get; set; }
        public string? UtmCampaign { get; set; }
        public string? WebsiteHoneypot { get; set; }
        public IFormFile? Resume { get; set; }
        public IFormFile? CoverLetter { get; set; }
    }
}
