using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.Public;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class PublicJobsRepository : IPublicJobsRepository
{
    private readonly PlatformDbContext _db;

    public PublicJobsRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Job>> ListNonDraftJobsAsync(CancellationToken ct = default) =>
        await _db.Jobs
            .AsNoTracking()
            .Where(j => j.Status != JobStatus.DRAFT)
            .ToListAsync(ct);

    public Task<Job?> FindNonDraftByCodeAsync(string jobCode, CancellationToken ct = default) =>
        _db.Jobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.JobCode == jobCode && j.Status != JobStatus.DRAFT, ct);
}
