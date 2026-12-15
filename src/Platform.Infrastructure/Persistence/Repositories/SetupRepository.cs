using Microsoft.EntityFrameworkCore;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Setup;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class SetupRepository : ISetupRepository
{
    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenantContext;

    public SetupRepository(PlatformDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public Task<Tenant?> GetCurrentTenantAsync(CancellationToken ct = default)
    {
        if (_tenantContext.TenantId is not long tenantId)
        {
            return Task.FromResult<Tenant?>(null);
        }

        return _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);
    }

    public Task<TenantSetting?> GetCurrentSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<string>> GetCurrentOriginsAsync(CancellationToken ct = default) =>
        await _db.TenantOrigins
            .AsNoTracking()
            .OrderBy(o => o.Origin)
            .Select(o => o.Origin)
            .ToListAsync(ct);

    public async Task ReplaceOriginsAsync(IReadOnlyList<string> origins, CancellationToken ct = default)
    {
        if (_tenantContext.TenantId is not long tenantId)
        {
            return;
        }

        var existing = await _db.TenantOrigins.ToListAsync(ct);
        _db.TenantOrigins.RemoveRange(existing);

        foreach (var origin in origins)
        {
            _db.TenantOrigins.Add(new TenantOrigin
            {
                TenantId = tenantId,
                Origin = origin
            });
        }
    }

    public Task<FileRecord?> GetLogoFileAsync(long fileId, CancellationToken ct = default) =>
        _db.Files.FirstOrDefaultAsync(f => f.Id == fileId, ct);

    public Task AddFileRecordAsync(FileRecord file, CancellationToken ct = default)
    {
        _db.Files.Add(file);
        return Task.CompletedTask;
    }

    public Task RemoveFileRecordAsync(FileRecord file, CancellationToken ct = default)
    {
        _db.Files.Remove(file);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
