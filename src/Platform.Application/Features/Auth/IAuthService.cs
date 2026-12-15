namespace Platform.Application.Features.Auth;

public interface IAuthService
{
    Task<CurrentUserDto> LoginAsync(LoginRequest request, string ipAddress, CancellationToken ct = default);
    Task<CurrentUserDto> GetCurrentUserAsync(long userId, CancellationToken ct = default);
    Task ChangePasswordAsync(long userId, ChangePasswordRequest request, string? ipAddress, CancellationToken ct = default);
}
