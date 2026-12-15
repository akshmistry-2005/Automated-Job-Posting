using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.LinkedIn;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class LinkedInRepository : ILinkedInRepository
{
    private readonly PlatformDbContext _db;

    public LinkedInRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<LinkedInConnection?> GetConnectionAsync(CancellationToken ct = default) =>
        _db.LinkedInConnections.FirstOrDefaultAsync(ct);

    public Task<LinkedInConnection?> GetConnectionForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.LinkedInConnections.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public Task UpsertConnectionAsync(LinkedInConnection connection, CancellationToken ct = default)
    {
        if (connection.Id == 0)
        {
            _db.LinkedInConnections.Add(connection);
        }
        else
        {
            _db.LinkedInConnections.Update(connection);
        }

        return Task.CompletedTask;
    }

    public Task DeleteConnectionAsync(LinkedInConnection connection, CancellationToken ct = default)
    {
        _db.LinkedInConnections.Remove(connection);
        return Task.CompletedTask;
    }

    public Task<LinkedInPostTemplate?> GetTemplateAsync(CancellationToken ct = default) =>
        _db.LinkedInPostTemplates.FirstOrDefaultAsync(ct);

    public Task<LinkedInPostTemplate?> GetTemplateForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.LinkedInPostTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public Task UpsertTemplateAsync(LinkedInPostTemplate template, CancellationToken ct = default)
    {
        if (template.Id == 0)
        {
            _db.LinkedInPostTemplates.Add(template);
        }
        else
        {
            _db.LinkedInPostTemplates.Update(template);
        }

        return Task.CompletedTask;
    }

    public Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public Task<TenantSetting?> GetTenantSettingsForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.TenantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public Task<JobPlatformPost?> GetLinkedInPlatformPostAsync(long jobId, CancellationToken ct = default) =>
        _db.JobPlatformPosts.FirstOrDefaultAsync(p => p.JobId == jobId && p.Platform == JobPlatform.LINKEDIN, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
