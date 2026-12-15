using System.Globalization;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.EvaluationAndOnboarding;

public sealed class EvaluationService : IEvaluationService
{
    private readonly IEvaluationAndOnboardingRepository _repository;
    private readonly ITemplateRenderer _renderer;
    private readonly IHtmlSanitizerService _sanitizer;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public EvaluationService(
        IEvaluationAndOnboardingRepository repository,
        ITemplateRenderer renderer,
        IHtmlSanitizerService sanitizer,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _renderer = renderer;
        _sanitizer = sanitizer;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public Task<IReadOnlyList<EvaluationJobCardDto>> ListEvaluationJobsAsync(CancellationToken ct = default) =>
        _repository.ListEvaluationJobsAsync(ct);

    public async Task<EvaluationJobDetailDto> GetJobEvaluationAsync(long jobId, CancellationToken ct = default)
    {
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var candidates = await _repository.ListInterviewScheduledForJobAsync(jobId, ct);
        var hiredCount = await _repository.CountHiredForJobAsync(jobId, ct);

        return new EvaluationJobDetailDto(
            job.Id,
            job.JobCode,
            job.Title,
            job.Vacancies,
            hiredCount,
            VacancyWarning: hiredCount >= job.Vacancies,
            candidates.Select(c => new EvaluationCandidateDto(
                c.Id,
                c.ApplicationCode,
                c.FullName,
                c.Email,
                c.TotalExperienceYears,
                c.SkillsText,
                c.Status,
                c.EvaluationRating,
                c.EvaluationNote)).ToList());
    }

    public async Task<EvaluationCandidateDto> SaveEvaluationNotesAsync(
        long applicationId,
        SaveEvaluationNotesRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        if (request.Rating is < 1 or > 5)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Rating must be between 1 and 5.",
                400,
                new Dictionary<string, string[]> { ["rating"] = ["Rating must be between 1 and 5."] });
        }

        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Application was not found.", 404);

        app.EvaluationRating = request.Rating;
        app.EvaluationNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "EVALUATION_NOTE_SAVED",
            "Application",
            applicationId.ToString(CultureInfo.InvariantCulture),
            new { rating = app.EvaluationRating },
            ip,
            ct);

        return new EvaluationCandidateDto(
            app.Id,
            app.ApplicationCode,
            app.FullName,
            app.Email,
            app.TotalExperienceYears,
            app.SkillsText,
            app.Status,
            app.EvaluationRating,
            app.EvaluationNote);
    }

    public async Task<PreviewOfferResultDto> PreviewOfferAsync(
        long applicationId,
        PreviewOfferRequest request,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var joiningDate = IstTimeHelper.ParseFutureOrTodayIstDate(request.JoiningDate, _clock.UtcNow);
        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Application was not found.", 404);
        var job = await _repository.GetJobByIdAsync(app.JobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();

        var values = BuildOfferValues(app, job, settings, joiningDate);
        var subject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
        var body = _renderer.Render(_sanitizer.Sanitize(request.BodyHtml), values, htmlEncodeValues: true);
        return new PreviewOfferResultDto(subject, _renderer.WrapInBrandedLayout(body, settings));
    }

    public async Task<HireResultDto> HireAsync(
        long applicationId,
        HireRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();

        var mailConn = await _repository.GetEmailConnectionAsync(ct);
        if (mailConn is null)
        {
            throw new DomainException(
                "EMAIL_NOT_CONFIGURED",
                "Email mailbox is not configured. Configure SMTP settings in Company Setup first.",
                409);
        }

        ValidateKnownTokens(request.Subject, request.BodyHtml);
        var joiningDate = IstTimeHelper.ParseFutureOrTodayIstDate(request.JoiningDate, _clock.UtcNow);

        var app = await _repository.GetApplicationByIdAsync(applicationId, ct)
            ?? throw new DomainException("APPLICATION_NOT_FOUND", "Application was not found.", 404);

        if (app.Status != ApplicationStatus.InterviewScheduled)
        {
            throw new DomainException(
                "INVALID_TRANSITION",
                $"Cannot hire candidate from status {app.Status}. Candidate must be in InterviewScheduled.",
                409);
        }

        var job = await _repository.GetJobByIdAsync(app.JobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var existingHires = await _repository.CountHiredForJobAsync(job.Id, ct);
        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var values = BuildOfferValues(app, job, settings, joiningDate);

        var sanitizedBody = _sanitizer.Sanitize(request.BodyHtml);
        var renderedSubject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
        var renderedBody = _renderer.Render(sanitizedBody, values, htmlEncodeValues: true);
        var wrappedHtml = _renderer.WrapInBrandedLayout(renderedBody, settings);

        var now = _clock.UtcNow;

        var outbox = new EmailOutbox
        {
            TenantId = tenantId,
            EmailType = EmailTemplateType.OfferLetter,
            ApplicationId = app.Id,
            ToEmail = app.Email,
            Subject = renderedSubject,
            BodyHtml = wrappedHtml,
            Status = EmailOutboxStatus.Queued,
            Attempts = 0,
            QueuedAt = now,
            NextAttemptAt = now,
            IdempotencyKey = $"offer:{tenantId}:{app.Id}"
        };

        await _repository.AddOutboxAsync(outbox, ct);
        await _repository.SaveChangesAsync(ct);

        var offer = await _repository.GetOfferByApplicationIdAsync(app.Id, ct);
        if (offer is null)
        {
            offer = new Offer
            {
                TenantId = tenantId,
                ApplicationId = app.Id,
                JoiningDate = joiningDate,
                Subject = renderedSubject,
                BodyHtml = wrappedHtml,
                OutboxId = outbox.Id,
                SentAt = now
            };
            await _repository.AddOfferAsync(offer, ct);
        }

        var prev = app.Hire();
        await _repository.AddStatusHistoryAsync(new ApplicationStatusHistory
        {
            TenantId = tenantId,
            ApplicationId = app.Id,
            FromStatus = prev,
            ToStatus = ApplicationStatus.Hired,
            Note = $"Hired with joining date {joiningDate:dd-MM-yyyy}.",
            ChangedBy = actor,
            ChangedAt = now
        }, ct);

        var existingCase = await _repository.GetOnboardingCaseByApplicationIdAsync(app.Id, ct);
        var onboardingCase = existingCase ?? new OnboardingCase
        {
            TenantId = tenantId,
            ApplicationId = app.Id,
            Status = OnboardingCaseStatus.InProgress,
            CreatedAt = now
        };

        if (existingCase is null)
        {
            await _repository.AddOnboardingCaseAsync(onboardingCase, ct);
            await _repository.SaveChangesAsync(ct);

            var docs = new[]
            {
                new OnboardingDocument { TenantId = tenantId, CaseId = onboardingCase.Id, DocType = OnboardingDocType.ID_PROOF, Status = OnboardingDocStatus.Pending },
                new OnboardingDocument { TenantId = tenantId, CaseId = onboardingCase.Id, DocType = OnboardingDocType.EDUCATION, Status = OnboardingDocStatus.Pending },
                new OnboardingDocument { TenantId = tenantId, CaseId = onboardingCase.Id, DocType = OnboardingDocType.PREV_EMPLOYMENT, Status = OnboardingDocStatus.Pending }
            };
            await _repository.AddOnboardingDocumentsAsync(docs, ct);
        }

        await _repository.SaveChangesAsync(ct);

        var newHiredCount = existingHires + 1;
        var vacancyWarning = newHiredCount > job.Vacancies || existingHires >= job.Vacancies;

        await _auditLogger.LogAsync(
            actor,
            "APPLICATION_HIRED",
            "Application",
            app.Id.ToString(CultureInfo.InvariantCulture),
            new { joiningDate = joiningDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), vacancyWarning },
            ip,
            ct);

        return new HireResultDto(
            app.Id,
            offer.Id,
            onboardingCase.Id,
            app.Status,
            joiningDate,
            vacancyWarning,
            newHiredCount,
            job.Vacancies);
    }

    private long RequireTenantId() =>
        _tenantContext.TenantId
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private void ValidateKnownTokens(string subject, string bodyHtml)
    {
        var unknown = _renderer.FindUnknownTokens(subject)
            .Concat(_renderer.FindUnknownTokens(bodyHtml))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (unknown.Count > 0)
        {
            throw new DomainException(
                "UNKNOWN_PLACEHOLDER",
                $"Unknown placeholder token(s): {string.Join(", ", unknown)}.",
                400,
                new Dictionary<string, string[]> { ["placeholders"] = unknown.ToArray() });
        }
    }

    private static Dictionary<string, string?> BuildOfferValues(
        Domain.Entities.Application app,
        Job job,
        TenantSetting settings,
        DateOnly joiningDate) =>
        new(StringComparer.Ordinal)
        {
            ["candidate_name"] = app.FullName,
            ["job_title"] = job.Title,
            ["job_id"] = job.JobCode,
            ["company_name"] = NullIfWhiteSpace(settings.CompanyName),
            ["years_of_experience"] = NullIfWhiteSpace(job.YearsExperienceText),
            ["job_description"] = NullIfWhiteSpace(job.DescriptionText),
            ["application_reference"] = app.ApplicationCode,
            ["joining_date"] = joiningDate.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture),
            ["hr_name"] = NullIfWhiteSpace(settings.HrName),
            ["hr_email"] = NullIfWhiteSpace(settings.HrEmail) ?? NullIfWhiteSpace(settings.ContactEmail)
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
