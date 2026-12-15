using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Common.Models;
using Platform.Application.Features.Setup;

namespace Platform.Api.Controllers;

[ApiController]
[Authorize]
[EnableCors("PortalPolicy")]
[Route("api/v1/admin/settings")]
public sealed class AdminSettingsController : ControllerBase
{
    private readonly ISetupService _setupService;
    private readonly IValidator<UpdateCompanyProfileRequest> _companyValidator;
    private readonly IValidator<UpdateOriginsRequest> _originsValidator;

    public AdminSettingsController(
        ISetupService setupService,
        IValidator<UpdateCompanyProfileRequest> companyValidator,
        IValidator<UpdateOriginsRequest> originsValidator)
    {
        _setupService = setupService;
        _companyValidator = companyValidator;
        _originsValidator = originsValidator;
    }

    [HttpGet("company")]
    public async Task<ActionResult<CompanyProfileDto>> GetCompany(CancellationToken ct) =>
        Ok(await _setupService.GetCompanyProfileAsync(ct));

    [HttpPut("company")]
    public async Task<ActionResult<CompanyProfileDto>> UpdateCompany(
        [FromBody] UpdateCompanyProfileRequest request,
        CancellationToken ct)
    {
        var validation = await _companyValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _setupService.UpdateCompanyProfileAsync(request, actor, ip, ct));
    }

    [HttpPost("logo")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<CompanyProfileDto>> UploadLogo(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ApiErrorResponse(new ApiErrorDetail("VALIDATION_ERROR", "Logo file is required.")));
        }

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        await using var stream = file.OpenReadStream();
        var result = await _setupService.UploadLogoAsync(file.FileName, file.ContentType, stream, actor, ip, ct);
        return Ok(result);
    }

    [HttpGet("logo")]
    public async Task<IActionResult> GetLogo(CancellationToken ct)
    {
        var logo = await _setupService.GetLogoAsync(ct);
        if (logo is null)
        {
            return NotFound(new ApiErrorResponse(new ApiErrorDetail("LOGO_NOT_FOUND", "Company logo has not been uploaded.")));
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{Path.GetFileName(logo.FileName)}\"";
        return File(logo.Content, logo.MimeType);
    }

    [HttpGet("origins")]
    public async Task<ActionResult<OriginsDto>> GetOrigins(CancellationToken ct) =>
        Ok(await _setupService.GetOriginsAsync(ct));

    [HttpPut("origins")]
    public async Task<ActionResult<OriginsDto>> UpdateOrigins(
        [FromBody] UpdateOriginsRequest request,
        CancellationToken ct)
    {
        var validation = await _originsValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await _setupService.UpdateOriginsAsync(request, actor, ip, ct));
    }

    private static ApiErrorResponse ToValidationError(FluentValidation.Results.ValidationResult validation)
    {
        var fields = validation.Errors
            .GroupBy(e => string.IsNullOrEmpty(e.PropertyName) ? "request" : char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ApiErrorResponse(new ApiErrorDetail("VALIDATION_ERROR", "One or more validation errors occurred.", fields));
    }
}
