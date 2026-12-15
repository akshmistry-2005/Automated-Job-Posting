using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Emails;

public sealed class EmailService : IEmailService
{
    private readonly IEmailRepository _repository;
    private readonly ITemplateRenderer _renderer;
    private readonly IHtmlSanitizerService _sanitizer;
    private readonly ISecretEncryptionService _encryption;
    private readonly IEmailSender _emailSender;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public EmailService(
        IEmailRepository repository,
        ITemplateRenderer renderer,
        IHtmlSanitizerService sanitizer,
        ISecretEncryptionService encryption,
        IEmailSender emailSender,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _renderer = renderer;
        _sanitizer = sanitizer;
        _encryption = encryption;
        _emailSender = emailSender;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public async Task<EmailConnectionDto> GetEmailConnectionAsync(CancellationToken ct = default)
    {
        var conn = await _repository.GetEmailConnectionAsync(ct);
        if (conn is null)
        {
            return new EmailConnectionDto(false, string.Empty, 587, SmtpSecurityMode.STARTTLS, string.Empty, false, string.Empty, string.Empty, null, null);
        }

        return MapConnection(conn);
    }

    public async Task<EmailConnectionDto> SaveEmailConnectionAsync(
        UpsertEmailConnectionRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var validator = new UpsertEmailConnectionRequestValidator();
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid SMTP configuration.",
                400,
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        var existing = await _repository.GetEmailConnectionAsync(ct);
        string encryptedPassword;
        if (request.Password is not null)
        {
            encryptedPassword = _encryption.Encrypt(request.Password);
        }
        else if (existing is not null)
        {
            encryptedPassword = existing.EncryptedPassword;
        }
        else if (request.Security == SmtpSecurityMode.NONE)
        {
            encryptedPassword = _encryption.Encrypt(string.Empty);
        }
        else
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "SMTP password is required when configuring a secured connection.",
                400,
                new Dictionary<string, string[]> { ["password"] = ["SMTP password is required."] });
        }

        var entity = existing ?? new EmailConnection { TenantId = tenantId };
        entity.Host = request.Host.Trim();
        entity.Port = request.Port;
        entity.Security = request.Security;
        entity.Username = request.Username.Trim();
        entity.EncryptedPassword = encryptedPassword;
        entity.FromName = request.FromName.Trim();
        entity.FromAddress = request.FromAddress.Trim();

        await _repository.UpsertEmailConnectionAsync(entity, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "EMAIL_CONNECTION_SAVED",
            "EmailConnection",
            entity.Id.ToString(),
            new { host = entity.Host, port = entity.Port, security = entity.Security.ToString(), fromAddress = entity.FromAddress },
            ip,
            ct);

        return MapConnection(entity);
    }

    public async Task<SendTestEmailResultDto> SendTestEmailAsync(string actor, string? ip, CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var conn = await _repository.GetEmailConnectionAsync(ct)
            ?? throw new DomainException(
                "EMAIL_NOT_CONFIGURED",
                "Email mailbox is not configured. Save SMTP settings first.",
                409);

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting { CompanyName = "Company" };
        var recipient = !string.IsNullOrWhiteSpace(settings.HrEmail) ? settings.HrEmail : conn.FromAddress;

        var smtp = new EmailSmtpSettings(
            conn.Host,
            conn.Port,
            conn.Security,
            conn.Username,
            string.IsNullOrEmpty(conn.EncryptedPassword) ? string.Empty : _encryption.Decrypt(conn.EncryptedPassword),
            conn.FromName,
            conn.FromAddress);

        var subject = $"SMTP Test Email — {settings.CompanyName}";
        var body = _renderer.WrapInBrandedLayout(
            "<p>Your SMTP configuration is verified and ready to send recruitment notifications.</p>",
            settings);

        bool ok;
        string? error = null;
        try
        {
            await _emailSender.SendAsync(smtp, recipient, subject, body, ct);
            ok = true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ok = false;
            error = ex.Message;
        }

        conn.LastTestAt = _clock.UtcNow;
        conn.LastTestOk = ok;
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "EMAIL_TEST_SENT",
            "EmailConnection",
            conn.Id.ToString(),
            new { ok },
            ip,
            ct);

        return new SendTestEmailResultDto(ok, error);
    }

    public async Task<SetupChecklistDto> GetChecklistAsync(CancellationToken ct = default)
    {
        var conn = await _repository.GetEmailConnectionAsync(ct);
        var templates = await EnsureTemplatesSeededAsync(ct);
        var googleConnected = await _repository.HasGoogleConnectionAsync(ct);
        return new SetupChecklistDto(
            EmailConfigured: conn is not null,
            TemplatesConfigured: templates.Count >= 4,
            GoogleConfigured: googleConnected);
    }

    public IReadOnlyList<PlaceholderInfoDto> GetPlaceholders() => _renderer.GetAllowedPlaceholders();

    public async Task<IReadOnlyList<EmailTemplateDto>> ListTemplatesAsync(CancellationToken ct = default)
    {
        var templates = await EnsureTemplatesSeededAsync(ct);
        return templates.OrderBy(t => t.TemplateType).Select(MapTemplate).ToList();
    }

    public async Task<EmailTemplateDto> GetTemplateAsync(EmailTemplateType type, CancellationToken ct = default)
    {
        var templates = await EnsureTemplatesSeededAsync(ct);
        var template = templates.FirstOrDefault(t => t.TemplateType == type)
            ?? throw new DomainException("TEMPLATE_NOT_FOUND", "Email template was not found.", 404);
        return MapTemplate(template);
    }

    public async Task<EmailTemplateDto> UpdateTemplateAsync(
        EmailTemplateType type,
        UpdateEmailTemplateRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var validator = new UpdateEmailTemplateRequestValidator();
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid email template.",
                400,
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var templates = await EnsureTemplatesSeededAsync(ct);
        var entity = templates.FirstOrDefault(t => t.TemplateType == type)
            ?? throw new DomainException("TEMPLATE_NOT_FOUND", "Email template was not found.", 404);

        entity.Name = request.Name.Trim();
        entity.Subject = request.Subject.Trim();
        entity.BodyHtml = _sanitizer.Sanitize(request.BodyHtml);
        entity.UpdatedAt = _clock.UtcNow;

        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "EMAIL_TEMPLATE_UPDATED",
            "EmailTemplate",
            entity.Id.ToString(),
            new { templateType = type.ToString() },
            ip,
            ct);

        return MapTemplate(entity);
    }

    public async Task<PreviewEmailResultDto> PreviewTemplateWithSampleAsync(
        EmailTemplateType type,
        UpdateEmailTemplateRequest? draft = null,
        CancellationToken ct = default)
    {
        string subjectTemplate;
        string bodyTemplate;

        if (draft is not null)
        {
            ValidateKnownTokens(draft.Subject, draft.BodyHtml);
            subjectTemplate = draft.Subject;
            bodyTemplate = _sanitizer.Sanitize(draft.BodyHtml);
        }
        else
        {
            var template = await GetTemplateAsync(type, ct);
            subjectTemplate = template.Subject;
            bodyTemplate = template.BodyHtml;
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting
        {
            CompanyName = "Pravion Technologies",
            Address = "401 Tech Park, Ahmedabad",
            ContactEmail = "careers@pravion.example",
            HrName = "Neha Kulkarni",
            HrEmail = "hr@pravion.example"
        };

        var values = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["candidate_name"] = "Riya Patel",
            ["job_title"] = "Senior .NET Developer",
            ["job_id"] = "JOB0001",
            ["company_name"] = Fallback(settings.CompanyName, "Pravion Technologies"),
            ["years_of_experience"] = "5-8 years",
            ["job_description"] = "Build scalable backend APIs.",
            ["application_reference"] = "APP-2026-0001",
            ["interview_date"] = "15 Dec 2026",
            ["interview_time"] = "11:00 AM IST",
            ["interview_mode"] = "ONLINE",
            ["interview_link"] = "https://meet.google.com/abc-defg-hij",
            ["interview_address"] = Fallback(settings.Address, "401 Tech Park, Ahmedabad"),
            ["interview_location"] = "Ahmedabad",
            ["joining_date"] = "04 Jan 2027",
            ["hr_name"] = Fallback(settings.HrName, "HR Team"),
            ["hr_email"] = Fallback(settings.HrEmail, "hr@pravion.example")
        };

        var subject = _renderer.Render(subjectTemplate, values, htmlEncodeValues: false);
        var renderedBody = _renderer.Render(bodyTemplate, values, htmlEncodeValues: true);
        return new PreviewEmailResultDto(subject, _renderer.WrapInBrandedLayout(renderedBody, settings));
    }

    public async Task<PreviewEmailResultDto> PreviewShortlistEmailAsync(
        long jobId,
        PreviewBulkEmailRequest request,
        CancellationToken ct = default)
    {
        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        var application = await _repository.GetApplicationByIdAsync(request.ApplicationId, ct);
        if (application is null || application.JobId != jobId)
        {
            throw new DomainException("APPLICATION_NOT_FOUND", "Application was not found for this job.", 404);
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var values = BuildCandidateValues(application, job, settings);
        var sanitizedBody = _sanitizer.Sanitize(request.BodyHtml);
        var subject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
        var renderedBody = _renderer.Render(sanitizedBody, values, htmlEncodeValues: true);
        return new PreviewEmailResultDto(subject, _renderer.WrapInBrandedLayout(renderedBody, settings));
    }

    public async Task<IReadOnlyList<EmailLogItemDto>> SendShortlistEmailsAsync(
        long jobId,
        SendShortlistEmailRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var conn = await _repository.GetEmailConnectionAsync(ct);
        if (conn is null)
        {
            throw new DomainException(
                "EMAIL_NOT_CONFIGURED",
                "Email mailbox is not configured. Configure SMTP settings in Company Setup before sending emails.",
                409);
        }

        var validator = new SendShortlistEmailRequestValidator();
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid shortlist email request.",
                400,
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));
        }

        ValidateKnownTokens(request.Subject, request.BodyHtml);

        var job = await _repository.GetJobByIdAsync(jobId, ct)
            ?? throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);

        var requestedIds = request.ApplicationIds.Distinct().ToList();
        var applications = await _repository.GetApplicationsByIdsForJobAsync(jobId, requestedIds, ct);
        if (applications.Count != requestedIds.Count)
        {
            throw new DomainException("APPLICATION_NOT_FOUND", "One or more selected applications were not found.", 404);
        }

        if (applications.Any(a => a.Status != ApplicationStatus.Shortlisted))
        {
            throw new DomainException("INVALID_APPLICATION_STATE", "Only Shortlisted candidates can receive shortlist emails.", 409);
        }

        var settings = await _repository.GetTenantSettingsAsync(ct) ?? new TenantSetting();
        var sanitizedBody = _sanitizer.Sanitize(request.BodyHtml);
        var now = _clock.UtcNow;

        var rows = new List<EmailOutbox>(applications.Count);
        foreach (var app in applications)
        {
            var values = BuildCandidateValues(app, job, settings);
            var subject = _renderer.Render(request.Subject, values, htmlEncodeValues: false);
            var renderedBody = _renderer.Render(sanitizedBody, values, htmlEncodeValues: true);
            var wrappedHtml = _renderer.WrapInBrandedLayout(renderedBody, settings);

            rows.Add(new EmailOutbox
            {
                TenantId = tenantId,
                EmailType = EmailTemplateType.Shortlist,
                ApplicationId = app.Id,
                ToEmail = app.Email,
                Subject = subject,
                BodyHtml = wrappedHtml,
                Status = EmailOutboxStatus.Queued,
                Attempts = 0,
                QueuedAt = now,
                NextAttemptAt = now,
                IdempotencyKey = $"shortlist:{tenantId}:{jobId}:{app.Id}:{Guid.NewGuid():N}"
            });
        }

        await _repository.AddOutboxAsync(rows, ct);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "SHORTLIST_EMAILS_QUEUED",
            "Job",
            jobId.ToString(),
            new { count = rows.Count },
            ip,
            ct);

        return rows.Select(MapOutbox).ToList();
    }

    public async Task<IReadOnlyList<EmailLogItemDto>> ListEmailLogAsync(CancellationToken ct = default)
    {
        var rows = await _repository.ListOutboxAsync(ct);
        return rows.Select(MapOutbox).ToList();
    }

    public async Task<EmailLogItemDto> RetryEmailAsync(
        long outboxId,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var row = await _repository.GetOutboxByIdAsync(outboxId, ct)
            ?? throw new DomainException("EMAIL_NOT_FOUND", "Email log entry was not found.", 404);

        if (row.Status != EmailOutboxStatus.Failed)
        {
            throw new DomainException("EMAIL_NOT_FAILED", "Only failed emails can be retried.", 409);
        }

        row.Status = EmailOutboxStatus.Queued;
        row.Attempts = 0;
        row.LastError = null;
        row.NextAttemptAt = _clock.UtcNow;

        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "EMAIL_RETRIED",
            "EmailOutbox",
            row.Id.ToString(),
            new { emailType = row.EmailType.ToString() },
            ip,
            ct);

        return MapOutbox(row);
    }

    public async Task EnqueueApplicantConfirmationAsync(
        DomainApplication application,
        Job job,
        CancellationToken ct = default)
    {
        var conn = await _repository.GetEmailConnectionForTenantAsync(application.TenantId, ct);
        if (conn is null)
        {
            // Mailbox not configured yet; do not reject already-saved public application.
            return;
        }

        var settings = await _repository.GetTenantSettingsForTenantAsync(application.TenantId, ct) ?? new TenantSetting();
        var templates = await EnsureTemplatesSeededAsync(ct);
        var template = templates.First(t => t.TemplateType == EmailTemplateType.ApplicantConfirmation);

        var values = BuildCandidateValues(application, job, settings);
        var subject = _renderer.Render(template.Subject, values, htmlEncodeValues: false);
        var body = _renderer.Render(_sanitizer.Sanitize(template.BodyHtml), values, htmlEncodeValues: true);
        var wrapped = _renderer.WrapInBrandedLayout(body, settings);
        var now = _clock.UtcNow;

        var outbox = new EmailOutbox
        {
            TenantId = application.TenantId,
            EmailType = EmailTemplateType.ApplicantConfirmation,
            ApplicationId = application.Id,
            ToEmail = application.Email,
            Subject = subject,
            BodyHtml = wrapped,
            Status = EmailOutboxStatus.Queued,
            Attempts = 0,
            QueuedAt = now,
            NextAttemptAt = now,
            IdempotencyKey = $"confirm:{application.TenantId}:{application.Id}"
        };

        await _repository.AddOutboxAsync([outbox], ct);
        await _repository.SaveChangesAsync(ct);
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

    private async Task<IReadOnlyList<EmailTemplate>> EnsureTemplatesSeededAsync(CancellationToken ct)
    {
        var tenantId = RequireTenantId();
        var existing = (await _repository.ListTemplatesAsync(ct)).ToList();
        var missingTypes = Enum.GetValues<EmailTemplateType>()
            .Where(t => existing.All(e => e.TemplateType != t))
            .ToList();

        if (missingTypes.Count > 0)
        {
            var now = _clock.UtcNow;
            var toAdd = new List<EmailTemplate>(missingTypes.Count);
            foreach (var type in missingTypes)
            {
                var def = TemplateRenderer.GetDefaultTemplate(type);
                toAdd.Add(new EmailTemplate
                {
                    TenantId = tenantId,
                    TemplateType = type,
                    Name = def.Name,
                    Subject = def.Subject,
                    BodyHtml = def.BodyHtml,
                    UpdatedAt = now
                });
            }

            await _repository.AddTemplatesAsync(toAdd, ct);
            await _repository.SaveChangesAsync(ct);
            existing.AddRange(toAdd);
        }

        return existing;
    }

    private static Dictionary<string, string?> BuildCandidateValues(DomainApplication app, Job job, TenantSetting settings) =>
        new(StringComparer.Ordinal)
        {
            ["candidate_name"] = app.FullName,
            ["job_title"] = job.Title,
            ["job_id"] = job.JobCode,
            ["company_name"] = NullIfWhiteSpace(settings.CompanyName),
            ["years_of_experience"] = NullIfWhiteSpace(job.YearsExperienceText),
            ["job_description"] = NullIfWhiteSpace(job.DescriptionText),
            ["application_reference"] = app.ApplicationCode,
            ["interview_location"] = NullIfWhiteSpace(job.Location),
            ["interview_address"] = NullIfWhiteSpace(settings.Address),
            ["hr_name"] = NullIfWhiteSpace(settings.HrName),
            ["hr_email"] = NullIfWhiteSpace(settings.HrEmail) ?? NullIfWhiteSpace(settings.ContactEmail)
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Fallback(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static EmailConnectionDto MapConnection(EmailConnection c) =>
        new(
            true,
            c.Host,
            c.Port,
            c.Security,
            c.Username,
            !string.IsNullOrEmpty(c.EncryptedPassword),
            c.FromName,
            c.FromAddress,
            c.LastTestAt,
            c.LastTestOk);

    private static EmailTemplateDto MapTemplate(EmailTemplate t) =>
        new(t.TemplateType, t.Name, t.Subject, t.BodyHtml, t.UpdatedAt);

    private static EmailLogItemDto MapOutbox(EmailOutbox o) =>
        new(o.Id, o.EmailType, o.ApplicationId, o.ToEmail, o.Subject, o.Status, o.Attempts, o.LastError, o.QueuedAt, o.SentAt);
}
