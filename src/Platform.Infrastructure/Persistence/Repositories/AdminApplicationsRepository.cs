using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.Applications;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class AdminApplicationsRepository : IAdminApplicationsRepository
{
    private readonly PlatformDbContext _db;

    public AdminApplicationsRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Job>> ListNonDraftJobsAsync(CancellationToken ct = default) =>
        await _db.Jobs
            .AsNoTracking()
            .Where(j => j.Status != JobStatus.DRAFT)
            .OrderByDescending(j => j.PostingDate)
            .ThenByDescending(j => j.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<JobApplicationCounts>> GetApplicationCountsByJobAsync(CancellationToken ct = default) =>
        await _db.Applications
            .AsNoTracking()
            .GroupBy(a => a.JobId)
            .Select(g => new JobApplicationCounts(
                g.Key,
                g.Count(),
                g.Count(a => a.Status == ApplicationStatus.Shortlisted)))
            .ToListAsync(ct);

    public Task<Job?> GetNonDraftJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobId && j.Status != JobStatus.DRAFT, ct);

    public async Task<IReadOnlyList<DomainApplication>> ListApplicationsForJobAsync(
        long jobId,
        string? sourceLabel,
        CancellationToken ct = default)
    {
        var query = _db.Applications
            .AsNoTracking()
            .Where(a => a.JobId == jobId);

        if (!string.IsNullOrWhiteSpace(sourceLabel))
        {
            query = query.Where(a => a.SourceLabel == sourceLabel);
        }

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DomainApplication>> ListShortlistedForJobAsync(long jobId, CancellationToken ct = default) =>
        await _db.Applications
            .AsNoTracking()
            .Where(a => a.JobId == jobId && a.Status == ApplicationStatus.Shortlisted)
            .OrderBy(a => a.FullName)
            .ThenBy(a => a.Id)
            .ToListAsync(ct);

    public Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId, ct);

    public async Task<IReadOnlyList<ApplicationStatusHistory>> ListStatusHistoryAsync(long applicationId, CancellationToken ct = default) =>
        await _db.ApplicationStatusHistories
            .AsNoTracking()
            .Where(h => h.ApplicationId == applicationId)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.Id)
            .ToListAsync(ct);

    public Task<FileRecord?> GetFileByIdAsync(long fileId, CancellationToken ct = default) =>
        _db.Files.FirstOrDefaultAsync(f => f.Id == fileId, ct);

    public Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default)
    {
        _db.ApplicationStatusHistories.Add(history);
        return Task.CompletedTask;
    }

    public async Task DeleteApplicationCascadeAsync(
        DomainApplication application,
        IReadOnlyList<FileRecord> files,
        CancellationToken ct = default)
    {
        var historyRows = await _db.ApplicationStatusHistories
            .Where(h => h.ApplicationId == application.Id)
            .ToListAsync(ct);

        _db.ApplicationStatusHistories.RemoveRange(historyRows);
        _db.Applications.Remove(application);
        if (files.Count > 0)
        {
            _db.Files.RemoveRange(files);
        }
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
