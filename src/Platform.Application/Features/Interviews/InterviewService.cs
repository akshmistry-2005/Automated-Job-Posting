using System.Globalization;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Interviews;

public sealed class InterviewService : IInterviewService
{
    private readonly IGoogleAndInterviewRepository _repository;
    private readonly ITemplateRenderer _renderer;
    private readonly IHtmlSanitizerService _sanitizer;
    private readonly IGoogleOAuthClient _oauthClient;
    private readonly IGoogleCalendarService _calendarService;
    private readonly ISecretEncryptionService _encryption;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public InterviewService(
        IGoogleAndInterviewRepository repository,
        ITemplateRenderer renderer,
        IHtmlSanitizerService sanitizer,
        IGoogleOAuthClient oauthClient,
        IGoogleCalendarService calendarService,
        ISecretEncryptionService encryption,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _renderer = renderer;
        _sanitizer = sanitizer;
        _oauthClient = oauthClient;
        _calendarService = calendarService;
        _encryption = encryption;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<PreviewInterviewResultDto> PreviewInterviewEmailAsync(
        long jobId,
        PreviewInterviewEmailRequest request,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var (startsAtUtc, endsAtUtc) = ParseSlot(request.InterviewDate, request.StartTimeIst, request.EndTimeIst);
        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        var app = await _repository.GetApplicationByIdAsync(request.ApplicationId, ct);
        if (app is null || app.JobId != jobId)
        {
            throw new DomainException("APPLICATION_NOT_FOUND", "Application was not found for this job.", 404);
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var effectiveAddress = request.Mode == InterviewMode.Offline
            ? Fallback(request.Address, settings.Address)
            : null;
        var effectiveLink = request.Mode == InterviewMode.Online
            ? Fallback(request.MeetingLink, "https://meet.google.com/preview-link")
            : null;

        var values = BuildInterviewValues(
            app,
            job,
            settings,
            request.Mode,
            startsAtUtc,
            endsAtUtc,
            effectiveAddress,
            effectiveLink);

        var sanitizedBody = _sanitizer.Sanitize(request.BodyHtml);
        var subject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
        var renderedBody = _renderer.Render(sanitizedBody, values, htmlEncodeValues: true);
        return new PreviewInterviewResultDto(subject, _renderer.WrapInBrandedLayout(renderedBody, settings));
    }

    public async Task<ScheduleInterviewResultDto> ScheduleInterviewAsync(
        long jobId,
        ScheduleInterviewRequest request,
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

        if (request.ApplicationIds.Count == 0)
        {
            throw new DomainException("VALIDATION_ERROR", "Select at least one candidate to schedule.", 400);
        }

        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var (startsAtUtc, endsAtUtc) = ParseSlot(request.InterviewDate, request.StartTimeIst, request.EndTimeIst);

        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var requestedIds = request.ApplicationIds.Distinct().ToList();
        var applications = await _repository.GetApplicationsByIdsForJobAsync(jobId, requestedIds, ct);
        if (applications.Count != requestedIds.Count)
        {
            throw new DomainException("APPLICATION_NOT_FOUND", "One or more selected applications were not found.", 404);
        }

        foreach (var app in applications)
        {
            if (app.Status is not (ApplicationStatus.Shortlisted or ApplicationStatus.InterviewScheduled))
            {
                throw new DomainException(
                    "INVALID_TRANSITION",
                    $"Candidate '{app.FullName}' has status {app.Status} and cannot be scheduled for an interview.",
                    409);
            }
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();

        string? address = null;
        string? meetingLink = null;
        string? googleEventId = null;

        if (request.Mode == InterviewMode.Offline)
        {
            address = !string.IsNullOrWhiteSpace(request.Address) ? request.Address.Trim() : settings.Address.Trim();
            if (string.IsNullOrWhiteSpace(address))
            {
                throw new DomainException(
                    "INTERVIEW_ADDRESS_REQUIRED",
                    "Office address is required for offline interviews.",
                    400,
                    new Dictionary<string, string[]> { ["address"] = ["Office address is required."] });
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.MeetingLink))
            {
                meetingLink = request.MeetingLink.Trim();
            }
            else
            {
                var googleConn = await _repository.GetGoogleConnectionAsync(ct);
                if (googleConn is null)
                {
                    throw new DomainException(
                        "GOOGLE_NOT_CONNECTED",
                        "Google Calendar is not connected. Connect Google in Setup or paste a Meet link manually.",
                        409);
                }

                try
                {
                    var refreshToken = _encryption.Decrypt(googleConn.EncryptedRefreshToken);
                    var accessToken = await _oauthClient.RefreshAccessTokenAsync(refreshToken, ct);
                    var meet = await _calendarService.CreateMeetEventAsync(
                        accessToken,
                        new GoogleMeetEventRequest(
                            $"Interview: {job.Title} ({job.JobCode})",
                            $"Scheduled interview batch ({applications.Count} candidate(s)) for {job.Title}.",
                            startsAtUtc,
                            endsAtUtc),
                        ct);

                    googleEventId = meet.EventId;
                    meetingLink = meet.MeetLink;
                }
                catch (DomainException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw new DomainException(
                        "GOOGLE_CALENDAR_ERROR",
                        $"Google Calendar Meet creation failed: {ex.Message} You may paste a Meet link manually.",
                        409);
                }
            }
        }

        var sanitizedBody = _sanitizer.Sanitize(request.BodyHtml);
        var now = _clock.UtcNow;

        var interview = new Interview
        {
            TenantId = tenantId,
            JobId = jobId,
            Mode = request.Mode,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            Address = address,
            MeetingLink = meetingLink,
            GoogleEventId = googleEventId,
            CreatedAt = now
        };

        await _repository.AddInterviewAsync(interview, ct);
        await _repository.SaveChangesAsync(ct);

        var outboxRows = new List<EmailOutbox>(applications.Count);
        var histories = new List<ApplicationStatusHistory>(applications.Count);

        foreach (var app in applications)
        {
            var values = BuildInterviewValues(app, job, settings, request.Mode, startsAtUtc, endsAtUtc, address, meetingLink);
            var subject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
            var renderedBody = _renderer.Render(sanitizedBody, values, htmlEncodeValues: true);
            var wrappedHtml = _renderer.WrapInBrandedLayout(renderedBody, settings);

            outboxRows.Add(new EmailOutbox
            {
                TenantId = tenantId,
                EmailType = EmailTemplateType.Interview,
                ApplicationId = app.Id,
                ToEmail = app.Email,
                Subject = subject,
                BodyHtml = wrappedHtml,
                Status = EmailOutboxStatus.Queued,
                Attempts = 0,
                QueuedAt = now,
                NextAttemptAt = now,
                IdempotencyKey = $"interview:{tenantId}:{interview.Id}:{app.Id}"
            });

            var prev = app.MarkInterviewScheduled();
            var modeLabel = request.Mode == InterviewMode.Online ? "Online" : "Offline";
            var actionVerb = prev == ApplicationStatus.InterviewScheduled ? "rescheduled" : "scheduled";
            histories.Add(new ApplicationStatusHistory
            {
                TenantId = tenantId,
                ApplicationId = app.Id,
                FromStatus = prev,
                ToStatus = ApplicationStatus.InterviewScheduled,
                Note = $"{modeLabel} interview {actionVerb} for {IstTimeHelper.FormatIstDate(startsAtUtc)} ({IstTimeHelper.FormatIstTimeRange(startsAtUtc, endsAtUtc)}).",
                ChangedBy = actor,
                ChangedAt = now
            });
        }

        await _repository.AddOutboxAsync(outboxRows, ct);
        await _repository.AddStatusHistoriesAsync(histories, ct);
        await _repository.SaveChangesAsync(ct);

        var links = applications.Zip(outboxRows, (app, outbox) => new InterviewCandidate
        {
            TenantId = tenantId,
            InterviewId = interview.Id,
            ApplicationId = app.Id,
            OutboxId = outbox.Id
        }).ToList();

        await _repository.AddInterviewCandidatesAsync(links, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "INTERVIEW_SCHEDULED",
            "Interview",
            interview.Id.ToString(),
            new { jobId, mode = request.Mode.ToString(), count = applications.Count },
            ip,
            ct);

        return new ScheduleInterviewResultDto(
            interview.Id,
            jobId,
            interview.Mode,
            interview.StartsAtUtc,
            interview.EndsAtUtc,
            interview.Address,
            interview.MeetingLink,
            interview.GoogleEventId,
            outboxRows.Count);
    }

    public Task<IReadOnlyList<InterviewScheduleItemDto>> ListScheduleAsync(CancellationToken ct = default) =>
        _repository.ListInterviewScheduleAsync(ct);

    private long RequireTenantId() =>
        _tenantContext.TenantId
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

    private (DateTime StartsAtUtc, DateTime EndsAtUtc) ParseSlot(string dateRaw, string startRaw, string endRaw)
    {
        if (!DateOnly.TryParseExact(dateRaw.Trim(), ["yyyy-MM-dd", "dd-MM-yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateIst))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid interview date format.",
                400,
                new Dictionary<string, string[]> { ["interviewDate"] = ["Use YYYY-MM-DD or DD-MM-YYYY date."] });
        }

        if (!TimeOnly.TryParseExact(startRaw.Trim(), ["HH:mm", "H:mm", "hh:mm tt", "h:mm tt"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var startIst))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid start time format.",
                400,
                new Dictionary<string, string[]> { ["startTimeIst"] = ["Provide start time (HH:mm)."] });
        }

        if (!TimeOnly.TryParseExact(endRaw.Trim(), ["HH:mm", "H:mm", "hh:mm tt", "h:mm tt"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var endIst))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid end time format.",
                400,
                new Dictionary<string, string[]> { ["endTimeIst"] = ["Provide end time (HH:mm)."] });
        }

        return IstTimeHelper.ParseIstSlotToUtc(dateIst, startIst, endIst, _clock.UtcNow);
    }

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

    private static Dictionary<string, string?> BuildInterviewValues(
        DomainApplication app,
        Job job,
        TenantSetting settings,
        InterviewMode mode,
        DateTime startsAtUtc,
        DateTime endsAtUtc,
        string? address,
        string? meetingLink)
    {
        var modeText = mode == InterviewMode.Online ? "Online" : "Offline";
        var locationText = mode == InterviewMode.Online ? meetingLink : address;

        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["candidate_name"] = app.FullName,
            ["job_title"] = job.Title,
            ["job_id"] = job.JobCode,
            ["company_name"] = NullIfWhiteSpace(settings.CompanyName),
            ["years_of_experience"] = NullIfWhiteSpace(job.YearsExperienceText),
            ["job_description"] = NullIfWhiteSpace(job.DescriptionText),
            ["application_reference"] = app.ApplicationCode,
            ["interview_date"] = IstTimeHelper.FormatIstDate(startsAtUtc),
            ["interview_time"] = IstTimeHelper.FormatIstTimeRange(startsAtUtc, endsAtUtc),
            ["interview_mode"] = modeText,
            ["interview_link"] = NullIfWhiteSpace(meetingLink),
            ["interview_address"] = NullIfWhiteSpace(address),
            ["interview_location"] = NullIfWhiteSpace(locationText),
            ["hr_name"] = NullIfWhiteSpace(settings.HrName),
            ["hr_email"] = NullIfWhiteSpace(settings.HrEmail) ?? NullIfWhiteSpace(settings.ContactEmail)
        };
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Fallback(string? primary, string? secondary) =>
        !string.IsNullOrWhiteSpace(primary) ? primary.Trim() : NullIfWhiteSpace(secondary);
}
