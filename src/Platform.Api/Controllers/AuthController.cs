using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Platform.Api.Middleware;
using Platform.Application.Common.Models;
using Platform.Application.Features.Auth;

namespace Platform.Api.Controllers;

[ApiController]
[EnableCors("PortalPolicy")]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;
    private readonly IHostEnvironment _environment;

    public AuthController(
        IAuthService authService,
        IValidator<LoginRequest> loginValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator,
        IHostEnvironment environment)
    {
        _authService = authService;
        _loginValidator = loginValidator;
        _changePasswordValidator = changePasswordValidator;
        _environment = environment;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<CurrentUserDto>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var validation = await _loginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var user = await _authService.LoginAsync(request, ip, ct);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
            new("tenant_id", user.TenantId.ToString(CultureInfo.InvariantCulture)),
            new("tenant_slug", user.TenantSlug)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        IssueCsrfCookie();

        return Ok(user);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Response.Cookies.Delete(TenantAndCsrfMiddleware.CsrfCookieName);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new ApiErrorResponse(new ApiErrorDetail("UNAUTHORIZED", "Authentication is required.")));
        }

        var user = await _authService.GetCurrentUserAsync(userId, ct);
        if (string.IsNullOrWhiteSpace(Request.Cookies[TenantAndCsrfMiddleware.CsrfCookieName]))
        {
            IssueCsrfCookie();
        }

        return Ok(user);
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var validation = await _changePasswordValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return BadRequest(ToValidationError(validation));
        }

        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new ApiErrorResponse(new ApiErrorDetail("UNAUTHORIZED", "Authentication is required.")));
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        await _authService.ChangePasswordAsync(userId, request, ip, ct);
        return NoContent();
    }

    private void IssueCsrfCookie()
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var isLocal = _environment.IsDevelopment() || _environment.IsEnvironment("Testing");
        Response.Cookies.Append(TenantAndCsrfMiddleware.CsrfCookieName, token, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Secure = !isLocal,
            Path = "/"
        });
    }

    private bool TryGetUserId(out long userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out userId);
    }

    private static ApiErrorResponse ToValidationError(FluentValidation.Results.ValidationResult validation)
    {
        var fields = validation.Errors
            .GroupBy(e => char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        return new ApiErrorResponse(new ApiErrorDetail("VALIDATION_ERROR", "One or more validation errors occurred.", fields));
    }
}
