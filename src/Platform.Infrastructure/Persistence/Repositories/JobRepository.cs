using Microsoft.EntityFrameworkCore;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Jobs;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class JobRepository : IJobRepository
{
    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenantContext;

    public JobRepository(PlatformDbContext db, ITenantContext tenantContext)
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

        return _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct);
    }

    public async Task<long> PeekCurrentCounterAsync(string counterKey, CancellationToken ct = default) =>
        await _db.Counters
            .AsNoTracking()
            .Where(c => c.CounterKey == counterKey)
            .Select(c => c.Value)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Job>> ListAdminJobsAsync(CancellationToken ct = default) =>
        await _db.Jobs
            .AsNoTracking()
            .OrderByDescending(j => j.PostingDate)
            .ThenByDescending(j => j.Id)
            .ToListAsync(ct);

    public Task<Job?> GetByIdAsync(long id, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == id, ct);

    public Task AddJobAsync(Job job, CancellationToken ct = default)
    {
        _db.Jobs.Add(job);
        return Task.CompletedTask;
    }

    public Task AddPlatformPostsAsync(IEnumerable<JobPlatformPost> posts, CancellationToken ct = default)
    {
        _db.JobPlatformPosts.AddRange(posts);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
