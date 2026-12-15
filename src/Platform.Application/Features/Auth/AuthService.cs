using Platform.Application.Common.Interfaces;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Auth;

public sealed class AuthService : IAuthService
{
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly IAuthRepository _authRepository;
    private readonly IPasswordHashService _passwordHashService;
    private readonly ILoginThrottleService _loginThrottleService;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public AuthService(
        IAuthRepository authRepository,
        IPasswordHashService passwordHashService,
        ILoginThrottleService loginThrottleService,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _authRepository = authRepository;
        _passwordHashService = passwordHashService;
        _loginThrottleService = loginThrottleService;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<CurrentUserDto> LoginAsync(LoginRequest request, string ipAddress, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (_loginThrottleService.IsBlocked(ipAddress, normalizedEmail))
        {
            throw new DomainException(
                "RATE_LIMITED",
                "Too many failed sign-in attempts. Please try again in 15 minutes.",
                429);
        }

        var match = await _authRepository.FindByEmailAsync(normalizedEmail, ct);
        if (match is null ||
            !match.User.IsActive ||
            !match.Tenant.IsActive ||
            !_passwordHashService.VerifyPassword(match.User.PasswordHash, request.Password))
        {
            _loginThrottleService.RecordFailure(ipAddress, normalizedEmail);
            throw new DomainException("INVALID_CREDENTIALS", InvalidCredentialsMessage, 401);
        }

        _tenantContext.SetTenant(match.Tenant.Id, match.Tenant.Slug);
        _loginThrottleService.Reset(ipAddress, normalizedEmail);
        await _authRepository.UpdateLastLoginAsync(match.User.Id, _clock.UtcNow, ct);
        await _auditLogger.LogAsync(
            actor: match.User.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            action: "AUTH_LOGIN",
            entityType: "User",
            entityId: match.User.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            details: new { tenantSlug = match.Tenant.Slug },
            ip: ipAddress,
            ct: ct);

        return new CurrentUserDto(
            match.User.Id,
            match.User.Email,
            match.User.FullName,
            match.Tenant.Id,
            match.Tenant.Slug,
            match.CompanyName);
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(long userId, CancellationToken ct = default)
    {
        var match = await _authRepository.FindByIdAsync(userId, ct);
        if (match is null || !match.User.IsActive || !match.Tenant.IsActive)
        {
            throw new DomainException("UNAUTHORIZED", "Authentication is required.", 401);
        }

        return new CurrentUserDto(
            match.User.Id,
            match.User.Email,
            match.User.FullName,
            match.Tenant.Id,
            match.Tenant.Slug,
            match.CompanyName);
    }

    public async Task ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        string? ipAddress,
        CancellationToken ct = default)
    {
        var match = await _authRepository.FindByIdAsync(userId, ct);
        if (match is null || !match.User.IsActive || !match.Tenant.IsActive)
        {
            throw new DomainException("UNAUTHORIZED", "Authentication is required.", 401);
        }

        if (!_passwordHashService.VerifyPassword(match.User.PasswordHash, request.CurrentPassword))
        {
            throw new DomainException(
                "INVALID_CURRENT_PASSWORD",
                "Current password is incorrect.",
                400,
                new Dictionary<string, string[]>
                {
                    ["currentPassword"] = ["Current password is incorrect."]
                });
        }

        var newHash = _passwordHashService.HashPassword(request.NewPassword);
        await _authRepository.UpdatePasswordHashAsync(match.User.Id, newHash, ct);
        await _auditLogger.LogAsync(
            actor: match.User.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            action: "AUTH_CHANGE_PASSWORD",
            entityType: "User",
            entityId: match.User.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ip: ipAddress,
            ct: ct);
    }
}
