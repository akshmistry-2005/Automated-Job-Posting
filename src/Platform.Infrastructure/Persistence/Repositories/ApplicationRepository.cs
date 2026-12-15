using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.Public;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class ApplicationRepository : IApplicationRepository
{
    private readonly PlatformDbContext _db;

    public ApplicationRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsForJobAndEmailAsync(long jobId, string emailNormalized, CancellationToken ct = default) =>
        _db.Applications.AnyAsync(a => a.JobId == jobId && a.EmailNormalized == emailNormalized, ct);

    public Task AddFileAsync(FileRecord file, CancellationToken ct = default)
    {
        _db.Files.Add(file);
        return Task.CompletedTask;
    }

    public Task AddApplicationAsync(Domain.Entities.Application application, CancellationToken ct = default)
    {
        _db.Applications.Add(application);
        return Task.CompletedTask;
    }

    public Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default)
    {
        _db.ApplicationStatusHistories.Add(history);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
