using Microsoft.EntityFrameworkCore;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class TenantRepository : ITenantRepository
{
    private readonly PlatformDbContext _db;

    public TenantRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<Tenant?> FindActiveBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.IsActive && t.Slug == normalized, ct);
    }

    public async Task<IReadOnlyList<string>> GetActiveOriginsBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        return await _db.TenantOrigins
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Join(
                _db.Tenants.Where(t => t.IsActive && t.Slug == normalized),
                origin => origin.TenantId,
                tenant => tenant.Id,
                (origin, _) => origin.Origin)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetAllActiveOriginsAsync(CancellationToken ct = default)
    {
        return await _db.TenantOrigins
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Join(
                _db.Tenants.Where(t => t.IsActive),
                origin => origin.TenantId,
                tenant => tenant.Id,
                (origin, _) => origin.Origin)
            .Distinct()
            .ToListAsync(ct);
    }
}
