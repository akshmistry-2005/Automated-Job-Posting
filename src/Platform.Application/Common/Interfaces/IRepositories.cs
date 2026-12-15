using Platform.Domain.Entities;

namespace Platform.Application.Common.Interfaces;

public sealed record UserWithTenant(User User, Tenant Tenant, string CompanyName);

public interface IAuthRepository
{
    Task<UserWithTenant?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task<UserWithTenant?> FindByIdAsync(long userId, CancellationToken ct = default);
    Task UpdatePasswordHashAsync(long userId, string newHash, CancellationToken ct = default);
    Task UpdateLastLoginAsync(long userId, DateTime utcNow, CancellationToken ct = default);
}

public interface ITenantRepository
{
    Task<Tenant?> FindActiveBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetActiveOriginsBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetAllActiveOriginsAsync(CancellationToken ct = default);
}

public interface ICounterService
{
    Task<long> NextAsync(long tenantId, string counterKey, CancellationToken ct = default);
}
