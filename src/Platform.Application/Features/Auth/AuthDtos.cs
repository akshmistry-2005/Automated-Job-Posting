namespace Platform.Application.Features.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record CurrentUserDto(
    long UserId,
    string Email,
    string FullName,
    long TenantId,
    string TenantSlug,
    string CompanyName);
