using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.Interviews;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class GoogleAndInterviewRepository : IGoogleAndInterviewRepository
{
    private readonly PlatformDbContext _db;

    public GoogleAndInterviewRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<GoogleConnection?> GetGoogleConnectionAsync(CancellationToken ct = default) =>
        _db.GoogleConnections.FirstOrDefaultAsync(ct);

    public Task<GoogleConnection?> GetGoogleConnectionForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.GoogleConnections.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public Task UpsertGoogleConnectionAsync(GoogleConnection connection, CancellationToken ct = default)
    {
        if (connection.Id == 0)
        {
            _db.GoogleConnections.Add(connection);
        }
        else
        {
            _db.GoogleConnections.Update(connection);
        }

        return Task.CompletedTask;
    }

    public Task DeleteGoogleConnectionAsync(GoogleConnection connection, CancellationToken ct = default)
    {
        _db.GoogleConnections.Remove(connection);
        return Task.CompletedTask;
    }

    public Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public async Task<IReadOnlyList<DomainApplication>> GetApplicationsByIdsForJobAsync(
        long jobId,
        IReadOnlyList<long> applicationIds,
        CancellationToken ct = default) =>
        await _db.Applications
            .Where(a => a.JobId == jobId && applicationIds.Contains(a.Id))
            .OrderBy(a => a.Id)
            .ToListAsync(ct);

    public Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId, ct);

    public Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default) =>
        _db.EmailConnections.FirstOrDefaultAsync(ct);

    public Task AddInterviewAsync(Interview interview, CancellationToken ct = default)
    {
        _db.Interviews.Add(interview);
        return Task.CompletedTask;
    }

    public Task AddInterviewCandidatesAsync(IEnumerable<InterviewCandidate> rows, CancellationToken ct = default)
    {
        _db.InterviewCandidates.AddRange(rows);
        return Task.CompletedTask;
    }

    public Task AddOutboxAsync(IEnumerable<EmailOutbox> rows, CancellationToken ct = default)
    {
        _db.EmailOutbox.AddRange(rows);
        return Task.CompletedTask;
    }

    public Task AddStatusHistoriesAsync(IEnumerable<ApplicationStatusHistory> rows, CancellationToken ct = default)
    {
        _db.ApplicationStatusHistories.AddRange(rows);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<InterviewScheduleItemDto>> ListInterviewScheduleAsync(CancellationToken ct = default)
    {
        var interviews = await _db.Interviews
            .AsNoTracking()
            .OrderByDescending(i => i.StartsAtUtc)
            .ThenByDescending(i => i.Id)
            .ToListAsync(ct);

        if (interviews.Count == 0)
        {
            return [];
        }

        var interviewIds = interviews.Select(i => i.Id).ToList();
        var jobIds = interviews.Select(i => i.JobId).Distinct().ToList();

        var jobsById = await _db.Jobs
            .AsNoTracking()
            .Where(j => jobIds.Contains(j.Id))
            .ToDictionaryAsync(j => j.Id, ct);

        var links = await _db.InterviewCandidates
            .AsNoTracking()
            .Where(ic => interviewIds.Contains(ic.InterviewId))
            .ToListAsync(ct);

        var appIds = links.Select(l => l.ApplicationId).Distinct().ToList();
        var appsById = await _db.Applications
            .AsNoTracking()
            .Where(a => appIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, ct);

        return interviews.Select(i =>
        {
            jobsById.TryGetValue(i.JobId, out var job);
            var cands = links
                .Where(l => l.InterviewId == i.Id)
                .Select(l => appsById.TryGetValue(l.ApplicationId, out var a)
                    ? new InterviewScheduleCandidateDto(a.Id, a.ApplicationCode, a.FullName, a.Email, a.Status)
                    : null)
                .Where(c => c is not null)
                .Cast<InterviewScheduleCandidateDto>()
                .ToList();

            return new InterviewScheduleItemDto(
                i.Id,
                i.JobId,
                job?.JobCode ?? $"JOB#{i.JobId}",
                job?.Title ?? string.Empty,
                i.Mode,
                i.StartsAtUtc,
                i.EndsAtUtc,
                IstTimeHelper.FormatIstDate(i.StartsAtUtc),
                IstTimeHelper.FormatIstTimeRange(i.StartsAtUtc, i.EndsAtUtc),
                i.Address,
                i.MeetingLink,
                cands);
        }).ToList();
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
