using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Platform.Application.Features.Emails;
using Platform.Domain.Enums;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin")]
public sealed class AdminEmailAndTemplatesController : ControllerBase
{
    private readonly IEmailService _emailService;

    public AdminEmailAndTemplatesController(IEmailService emailService)
    {
        _emailService = emailService;
    }

    [HttpGet("settings/email")]
    public async Task<ActionResult<EmailConnectionDto>> GetEmailConnection(CancellationToken ct) =>
        Ok(await _emailService.GetEmailConnectionAsync(ct));

    [HttpPut("settings/email")]
    public async Task<ActionResult<EmailConnectionDto>> SaveEmailConnection(
        [FromBody] UpsertEmailConnectionRequest request,
        CancellationToken ct) =>
        Ok(await _emailService.SaveEmailConnectionAsync(request, Actor(), Ip(), ct));

    [HttpPost("settings/email/test")]
    public async Task<ActionResult<SendTestEmailResultDto>> SendTestEmail(CancellationToken ct) =>
        Ok(await _emailService.SendTestEmailAsync(Actor(), Ip(), ct));

    [HttpGet("settings/checklist")]
    public async Task<ActionResult<SetupChecklistDto>> GetChecklist(CancellationToken ct) =>
        Ok(await _emailService.GetChecklistAsync(ct));

    [HttpGet("placeholders")]
    public ActionResult<IReadOnlyList<PlaceholderInfoDto>> GetPlaceholders() =>
        Ok(_emailService.GetPlaceholders());

    [HttpGet("templates")]
    public async Task<ActionResult<IReadOnlyList<EmailTemplateDto>>> ListTemplates(CancellationToken ct) =>
        Ok(await _emailService.ListTemplatesAsync(ct));

    [HttpGet("templates/{type}")]
    public async Task<ActionResult<EmailTemplateDto>> GetTemplate(EmailTemplateType type, CancellationToken ct) =>
        Ok(await _emailService.GetTemplateAsync(type, ct));

    [HttpPut("templates/{type}")]
    public async Task<ActionResult<EmailTemplateDto>> UpdateTemplate(
        EmailTemplateType type,
        [FromBody] UpdateEmailTemplateRequest request,
        CancellationToken ct) =>
        Ok(await _emailService.UpdateTemplateAsync(type, request, Actor(), Ip(), ct));

    [HttpPost("templates/{type}/preview")]
    public async Task<ActionResult<PreviewEmailResultDto>> PreviewTemplate(
        EmailTemplateType type,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UpdateEmailTemplateRequest? draft,
        CancellationToken ct) =>
        Ok(await _emailService.PreviewTemplateWithSampleAsync(type, draft, ct));

    [HttpPost("jobs/{id:long}/emails/shortlist/preview")]
    public async Task<ActionResult<PreviewEmailResultDto>> PreviewShortlistEmail(
        long id,
        [FromBody] PreviewBulkEmailRequest request,
        CancellationToken ct) =>
        Ok(await _emailService.PreviewShortlistEmailAsync(id, request, ct));

    [HttpPost("jobs/{id:long}/emails/shortlist")]
    public async Task<ActionResult<IReadOnlyList<EmailLogItemDto>>> SendShortlistEmails(
        long id,
        [FromBody] SendShortlistEmailRequest request,
        CancellationToken ct)
    {
        var rows = await _emailService.SendShortlistEmailsAsync(id, request, Actor(), Ip(), ct);
        return Accepted(rows);
    }

    [HttpGet("emails")]
    public async Task<ActionResult<IReadOnlyList<EmailLogItemDto>>> ListEmails(CancellationToken ct) =>
        Ok(await _emailService.ListEmailLogAsync(ct));

    [HttpPost("emails/{id:long}/retry")]
    public async Task<ActionResult<EmailLogItemDto>> RetryEmail(long id, CancellationToken ct) =>
        Ok(await _emailService.RetryEmailAsync(id, Actor(), Ip(), ct));

    private string Actor() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
