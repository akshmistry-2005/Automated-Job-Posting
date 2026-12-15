using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.PlatformPosting;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class PlatformPostingRepository : IPlatformPostingRepository
{
    private readonly PlatformDbContext _db;

    public PlatformPostingRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<JobPlatformPost>> ListPlatformPostsAsync(long jobId, CancellationToken ct = default) =>
        await _db.JobPlatformPosts
            .Where(p => p.JobId == jobId)
            .OrderBy(p => p.Platform)
            .ToListAsync(ct);

    public Task<JobPlatformPost?> GetPlatformPostAsync(long jobId, JobPlatform platform, CancellationToken ct = default) =>
        _db.JobPlatformPosts.FirstOrDefaultAsync(p => p.JobId == jobId && p.Platform == platform, ct);

    public Task AddPlatformPostsAsync(IEnumerable<JobPlatformPost> posts, CancellationToken ct = default)
    {
        _db.JobPlatformPosts.AddRange(posts);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<AuditLogItemDto>> ListRecentAuditLogsAsync(int take = 100, CancellationToken ct = default) =>
        await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(take)
            .Select(a => new AuditLogItemDto(
                a.Id,
                a.Actor,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.DetailsJson,
                a.Ip,
                a.CreatedAt))
            .ToListAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
