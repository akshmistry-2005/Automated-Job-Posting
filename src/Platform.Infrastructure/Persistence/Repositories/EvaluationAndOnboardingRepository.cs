using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class EvaluationAndOnboardingRepository : IEvaluationAndOnboardingRepository
{
    private readonly PlatformDbContext _db;

    public EvaluationAndOnboardingRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EvaluationJobCardDto>> ListEvaluationJobsAsync(CancellationToken ct = default)
    {
        var jobs = await _db.Jobs
            .AsNoTracking()
            .Where(j => j.Status != JobStatus.DRAFT)
            .OrderByDescending(j => j.PostingDate)
            .ThenByDescending(j => j.Id)
            .ToListAsync(ct);

        if (jobs.Count == 0)
        {
            return [];
        }

        var jobIds = jobs.Select(j => j.Id).ToList();
        var counts = await _db.Applications
            .AsNoTracking()
            .Where(a => jobIds.Contains(a.JobId)
                     && (a.Status == ApplicationStatus.InterviewScheduled || a.Status == ApplicationStatus.Hired))
            .GroupBy(a => new { a.JobId, a.Status })
            .Select(g => new { g.Key.JobId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        return jobs.Select(j =>
        {
            var scheduled = counts.FirstOrDefault(c => c.JobId == j.Id && c.Status == ApplicationStatus.InterviewScheduled)?.Count ?? 0;
            var hired = counts.FirstOrDefault(c => c.JobId == j.Id && c.Status == ApplicationStatus.Hired)?.Count ?? 0;
            return new EvaluationJobCardDto(j.Id, j.JobCode, j.Title, j.Status, j.Vacancies, scheduled, hired);
        }).ToList();
    }

    public Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public async Task<IReadOnlyList<DomainApplication>> ListInterviewScheduledForJobAsync(long jobId, CancellationToken ct = default) =>
        await _db.Applications
            .Where(a => a.JobId == jobId && a.Status == ApplicationStatus.InterviewScheduled)
            .OrderBy(a => a.Id)
            .ToListAsync(ct);

    public Task<int> CountHiredForJobAsync(long jobId, CancellationToken ct = default) =>
        _db.Applications.CountAsync(a => a.JobId == jobId && a.Status == ApplicationStatus.Hired, ct);

    public Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId, ct);

    public Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default) =>
        _db.EmailConnections.FirstOrDefaultAsync(ct);

    public Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public Task<Offer?> GetOfferByApplicationIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.Offers.FirstOrDefaultAsync(o => o.ApplicationId == applicationId, ct);

    public Task AddOfferAsync(Offer offer, CancellationToken ct = default)
    {
        _db.Offers.Add(offer);
        return Task.CompletedTask;
    }

    public Task AddOutboxAsync(EmailOutbox outbox, CancellationToken ct = default)
    {
        _db.EmailOutbox.Add(outbox);
        return Task.CompletedTask;
    }

    public Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default)
    {
        _db.ApplicationStatusHistories.Add(history);
        return Task.CompletedTask;
    }

    public Task<OnboardingCase?> GetOnboardingCaseByApplicationIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.OnboardingCases.FirstOrDefaultAsync(c => c.ApplicationId == applicationId, ct);

    public Task<OnboardingCase?> GetOnboardingCaseByIdAsync(long caseId, CancellationToken ct = default) =>
        _db.OnboardingCases.FirstOrDefaultAsync(c => c.Id == caseId, ct);

    public Task AddOnboardingCaseAsync(OnboardingCase onboardingCase, CancellationToken ct = default)
    {
        _db.OnboardingCases.Add(onboardingCase);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<OnboardingDocument>> GetDocumentsForCaseAsync(long caseId, CancellationToken ct = default) =>
        await _db.OnboardingDocuments
            .Where(d => d.CaseId == caseId)
            .OrderBy(d => d.DocType)
            .ToListAsync(ct);

    public Task AddOnboardingDocumentsAsync(IEnumerable<OnboardingDocument> docs, CancellationToken ct = default)
    {
        _db.OnboardingDocuments.AddRange(docs);
        return Task.CompletedTask;
    }

    public Task<OnboardingDocument?> GetDocumentAsync(long caseId, OnboardingDocType docType, CancellationToken ct = default) =>
        _db.OnboardingDocuments.FirstOrDefaultAsync(d => d.CaseId == caseId && d.DocType == docType, ct);

    public Task<int> CountFilesForDocumentAsync(long documentId, CancellationToken ct = default) =>
        _db.OnboardingDocumentFiles.CountAsync(f => f.DocumentId == documentId, ct);

    public Task AddFileRecordAsync(FileRecord file, CancellationToken ct = default)
    {
        _db.Files.Add(file);
        return Task.CompletedTask;
    }

    public Task AddDocumentFileLinkAsync(OnboardingDocumentFile link, CancellationToken ct = default)
    {
        _db.OnboardingDocumentFiles.Add(link);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<OnboardingCaseListItemDto>> ListOnboardingCasesAsync(CancellationToken ct = default)
    {
        var cases = await _db.OnboardingCases
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync(ct);

        if (cases.Count == 0)
        {
            return [];
        }

        var caseIds = cases.Select(c => c.Id).ToList();
        var appIds = cases.Select(c => c.ApplicationId).Distinct().ToList();

        var apps = await _db.Applications.AsNoTracking().Where(a => appIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        var jobIds = apps.Values.Select(a => a.JobId).Distinct().ToList();
        var jobs = await _db.Jobs.AsNoTracking().Where(j => jobIds.Contains(j.Id)).ToDictionaryAsync(j => j.Id, ct);
        var offers = await _db.Offers.AsNoTracking().Where(o => appIds.Contains(o.ApplicationId)).ToDictionaryAsync(o => o.ApplicationId, ct);
        var docs = await _db.OnboardingDocuments.AsNoTracking().Where(d => caseIds.Contains(d.CaseId)).ToListAsync(ct);

        return cases.Select(c =>
        {
            apps.TryGetValue(c.ApplicationId, out var app);
            Job? job = null;
            if (app is not null)
            {
                jobs.TryGetValue(app.JobId, out job);
            }

            offers.TryGetValue(c.ApplicationId, out var offer);
            var caseDocs = docs.Where(d => d.CaseId == c.Id).ToList();
            var verifiedCount = caseDocs.Count(d => d.Status is OnboardingDocStatus.Verified or OnboardingDocStatus.NotApplicable);

            return new OnboardingCaseListItemDto(
                c.Id,
                c.ApplicationId,
                app?.ApplicationCode ?? string.Empty,
                app?.FullName ?? string.Empty,
                job?.JobCode ?? string.Empty,
                job?.Title ?? string.Empty,
                offer?.JoiningDate ?? DateOnly.FromDateTime(c.CreatedAt),
                verifiedCount,
                caseDocs.Count > 0 ? caseDocs.Count : 3,
                c.Status);
        }).ToList();
    }

    public async Task<OnboardingCaseDetailDto?> GetOnboardingCaseDetailAsync(long caseId, CancellationToken ct = default)
    {
        var c = await _db.OnboardingCases.AsNoTracking().FirstOrDefaultAsync(x => x.Id == caseId, ct);
        if (c is null)
        {
            return null;
        }

        var app = await _db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.Id == c.ApplicationId, ct);
        var job = app is not null ? await _db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == app.JobId, ct) : null;
        var offer = await _db.Offers.AsNoTracking().FirstOrDefaultAsync(o => o.ApplicationId == c.ApplicationId, ct);
        var docs = await _db.OnboardingDocuments.AsNoTracking().Where(d => d.CaseId == c.Id).OrderBy(d => d.DocType).ToListAsync(ct);

        var docIds = docs.Select(d => d.Id).ToList();
        var links = await _db.OnboardingDocumentFiles.AsNoTracking().Where(l => docIds.Contains(l.DocumentId)).ToListAsync(ct);
        var fileIds = links.Select(l => l.FileId).Distinct().ToList();
        var files = await _db.Files.AsNoTracking().Where(f => fileIds.Contains(f.Id)).ToDictionaryAsync(f => f.Id, ct);

        var docDtos = docs.Select(d =>
        {
            var docFiles = links
                .Where(l => l.DocumentId == d.Id)
                .Select(l => files.TryGetValue(l.FileId, out var f)
                    ? new OnboardingUploadedFileDto(f.Id, f.OriginalName, f.MimeType, f.SizeBytes, f.CreatedAt)
                    : null)
                .Where(x => x is not null)
                .Cast<OnboardingUploadedFileDto>()
                .ToList();

            return new OnboardingDocumentDto(d.DocType, d.Status, d.Remark, d.VerifiedBy, d.VerifiedAt, docFiles);
        }).ToList();

        return new OnboardingCaseDetailDto(
            c.Id,
            c.ApplicationId,
            app?.ApplicationCode ?? string.Empty,
            app?.FullName ?? string.Empty,
            app?.Email ?? string.Empty,
            job?.JobCode ?? string.Empty,
            job?.Title ?? string.Empty,
            offer?.JoiningDate ?? DateOnly.FromDateTime(c.CreatedAt),
            c.Status,
            c.CreatedAt,
            c.CompletedAt,
            OnboardingCase.CanComplete(docs),
            docDtos);
    }

    public async Task<FileRecord?> GetOnboardingFileForCaseAsync(long caseId, long fileId, CancellationToken ct = default) =>
        await (
            from doc in _db.OnboardingDocuments.AsNoTracking()
            join link in _db.OnboardingDocumentFiles.AsNoTracking() on doc.Id equals link.DocumentId
            join file in _db.Files.AsNoTracking() on link.FileId equals file.Id
            where doc.CaseId == caseId && file.Id == fileId
            select file
        ).FirstOrDefaultAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
