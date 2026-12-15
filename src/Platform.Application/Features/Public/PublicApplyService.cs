using System.Net.Mail;
using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Emails;
using Platform.Application.Features.Setup;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.Public;

public sealed class PublicApplyService : IPublicApplyService
{
    private const long MaxPdfBytes = 5 * 1024 * 1024;

    private readonly IPublicJobsRepository _jobsRepository;
    private readonly IApplicationRepository _applicationRepository;
    private readonly IFileStore _fileStore;
    private readonly ICounterService _counterService;
    private readonly IApplyRateLimiter _rateLimiter;
    private readonly ITenantContext _tenantContext;
    private readonly IClock _clock;
    private readonly IEmailService? _emailService;

    public PublicApplyService(
        IPublicJobsRepository jobsRepository,
        IApplicationRepository applicationRepository,
        IFileStore fileStore,
        ICounterService counterService,
        IApplyRateLimiter rateLimiter,
        ITenantContext tenantContext,
        IClock clock,
        IEmailService? emailService = null)
    {
        _jobsRepository = jobsRepository;
        _applicationRepository = applicationRepository;
        _fileStore = fileStore;
        _counterService = counterService;
        _rateLimiter = rateLimiter;
        _tenantContext = tenantContext;
        _clock = clock;
        _emailService = emailService;
    }

    public async Task<PublicApplyResultDto> ApplyAsync(PublicApplyCommand command, CancellationToken ct = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);

        if (!_rateLimiter.TryConsume(command.IpAddress))
        {
            throw new DomainException("RATE_LIMITED", "Too many applications submitted. Please try again later.", 429);
        }

        if (!string.IsNullOrEmpty(command.WebsiteHoneypot))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid application submission.",
                400,
                new Dictionary<string, string[]> { ["websiteHoneypot"] = ["Must be empty."] });
        }

        var normalizedCode = command.JobCode.Trim().ToUpperInvariant();
        var job = await _jobsRepository.FindNonDraftByCodeAsync(normalizedCode, ct);
        if (job is null || job.Status == JobStatus.DRAFT || !HasCareerPage(job))
        {
            throw new DomainException("JOB_NOT_FOUND", "Job was not found.", 404);
        }

        if (job.Status == JobStatus.CLOSED)
        {
            throw new DomainException("JOB_CLOSED", "This position is no longer accepting applications.", 409);
        }

        ValidateFields(command);

        var resumeBytes = await ValidateAndBufferPdfAsync(command.Resume!, "resume", FilePurpose.RESUME, ct);
        var coverBytes = await ValidateAndBufferPdfAsync(command.CoverLetter!, "coverLetter", FilePurpose.COVER_LETTER, ct);

        var emailTrimmed = command.Email!.Trim();
        var emailNormalized = emailTrimmed.ToLowerInvariant();
        if (await _applicationRepository.ExistsForJobAndEmailAsync(job.Id, emailNormalized, ct))
        {
            throw new DomainException("DUPLICATE_APPLICATION", "You have already applied for this role.", 409);
        }

        var now = _clock.UtcNow;
        var resumeStored = await SaveFileAsync(tenantId, FilePurpose.RESUME, command.Resume!, resumeBytes, now, ct);
        var coverStored = await SaveFileAsync(tenantId, FilePurpose.COVER_LETTER, command.CoverLetter!, coverBytes, now, ct);

        var seq = await _counterService.NextAsync(tenantId, $"APP-{now.Year}", ct);
        var appCode = Domain.Entities.Application.FormatApplicationCode(now.Year, seq);

        var application = new Domain.Entities.Application
        {
            TenantId = tenantId,
            JobId = job.Id,
            ApplicationCode = appCode,
            FullName = command.FullName!.Trim(),
            Email = emailTrimmed,
            EmailNormalized = emailNormalized,
            TotalExperienceYears = command.TotalExperienceYears!.Value,
            SkillsText = command.Skills!.Trim(),
            ResumeFileId = resumeStored.Id,
            CoverLetterFileId = coverStored.Id,
            ConsentAcceptedAt = now,
            Status = ApplicationStatus.Applied,
            SourceLabel = Domain.Entities.Application.DeriveSourceLabel(command.UtmSource),
            UtmSource = TrimOrNull(command.UtmSource),
            UtmMedium = TrimOrNull(command.UtmMedium),
            UtmCampaign = TrimOrNull(command.UtmCampaign),
            CreatedAt = now
        };

        await _applicationRepository.AddApplicationAsync(application, ct);
        await _applicationRepository.SaveChangesAsync(ct);

        await _applicationRepository.AddStatusHistoryAsync(new ApplicationStatusHistory
        {
            TenantId = tenantId,
            ApplicationId = application.Id,
            FromStatus = null,
            ToStatus = ApplicationStatus.Applied,
            Note = "Application submitted via career website.",
            ChangedBy = "applicant",
            ChangedAt = now
        }, ct);
        await _applicationRepository.SaveChangesAsync(ct);

        if (_emailService is not null)
        {
            await _emailService.EnqueueApplicantConfirmationAsync(application, job, ct);
        }

        return new PublicApplyResultDto(appCode, "Application submitted successfully.");
    }

    private async Task<FileRecord> SaveFileAsync(
        long tenantId,
        FilePurpose purpose,
        PublicApplyFileInput input,
        byte[] bytes,
        DateTime now,
        CancellationToken ct)
    {
        await using var ms = new MemoryStream(bytes);
        var stored = await _fileStore.SaveAsync(tenantId, purpose, ms, ct);
        var record = new FileRecord
        {
            TenantId = tenantId,
            Purpose = purpose,
            StorageKey = stored.StorageKey,
            OriginalName = Path.GetFileName(input.FileName),
            MimeType = "application/pdf",
            SizeBytes = stored.SizeBytes,
            Sha256 = stored.Sha256,
            CreatedAt = now
        };
        await _applicationRepository.AddFileAsync(record, ct);
        await _applicationRepository.SaveChangesAsync(ct);
        return record;
    }

    private static async Task<byte[]> ValidateAndBufferPdfAsync(
        PublicApplyFileInput file,
        string fieldName,
        FilePurpose purpose,
        CancellationToken ct)
    {
        if (file.Content.CanSeek)
        {
            if (file.Content.Length == 0)
            {
                throw new DomainException(
                    "VALIDATION_ERROR",
                    $"{fieldName} cannot be empty.",
                    400,
                    new Dictionary<string, string[]> { [fieldName] = ["File cannot be empty."] });
            }

            if (file.Content.Length > MaxPdfBytes)
            {
                throw new DomainException("FILE_TOO_LARGE", $"{fieldName} exceeds the 5 MB limit.", 413);
            }
        }

        await using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, ct);
        if (buffer.Length == 0)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                $"{fieldName} cannot be empty.",
                400,
                new Dictionary<string, string[]> { [fieldName] = ["File cannot be empty."] });
        }

        if (buffer.Length > MaxPdfBytes)
        {
            throw new DomainException("FILE_TOO_LARGE", $"{fieldName} exceeds the 5 MB limit.", 413);
        }

        var bytes = buffer.ToArray();
        var headerLen = Math.Min(bytes.Length, 16);
        if (!FileSignatureChecker.IsValidSignature(purpose, file.FileName, file.ContentType, bytes.AsSpan(0, headerLen)))
        {
            throw new DomainException("UNSUPPORTED_FILE_TYPE", $"{fieldName} must be a valid PDF file.", 415);
        }

        return bytes;
    }

    private static void ValidateFields(PublicApplyCommand command)
    {
        var fields = new Dictionary<string, List<string>>();

        void AddFieldError(string key, string msg)
        {
            if (!fields.TryGetValue(key, out var list))
            {
                list = [];
                fields[key] = list;
            }
            list.Add(msg);
        }

        var fullName = command.FullName?.Trim() ?? string.Empty;
        if (fullName.Length is < 2 or > 150)
        {
            AddFieldError("fullName", "Full name must be between 2 and 150 characters.");
        }

        var email = command.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(email) || email.Length > 255 || !IsValidEmail(email))
        {
            AddFieldError("email", "A valid email address is required.");
        }

        if (command.TotalExperienceYears is null || command.TotalExperienceYears < 0 || command.TotalExperienceYears > 60)
        {
            AddFieldError("totalExperienceYears", "Total experience years must be between 0 and 60.");
        }

        var skills = command.Skills?.Trim() ?? string.Empty;
        if (skills.Length is < 1 or > 500)
        {
            AddFieldError("skills", "Skills must be between 1 and 500 characters.");
        }

        if (!string.Equals(command.ConsentAccepted?.Trim(), "true", StringComparison.OrdinalIgnoreCase))
        {
            AddFieldError("consentAccepted", "Consent must be accepted.");
        }

        if ((command.UtmSource?.Length ?? 0) > 128) AddFieldError("utmSource", "Max 128 characters.");
        if ((command.UtmMedium?.Length ?? 0) > 128) AddFieldError("utmMedium", "Max 128 characters.");
        if ((command.UtmCampaign?.Length ?? 0) > 128) AddFieldError("utmCampaign", "Max 128 characters.");

        if (command.Resume is null) AddFieldError("resume", "Resume PDF is required.");
        if (command.CoverLetter is null) AddFieldError("coverLetter", "Cover letter PDF is required.");

        if (fields.Count > 0)
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Please check the highlighted application fields.",
                400,
                fields.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray()));
        }
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new MailAddress(email);
            return string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string? TrimOrNull(string? val) =>
        string.IsNullOrWhiteSpace(val) ? null : val.Trim();

    private static bool HasCareerPage(Job job)
    {
        var platforms = JsonSerializer.Deserialize<List<string>>(job.PlatformsJson) ?? [];
        return platforms.Any(p => p.Equals(nameof(JobPlatform.CAREER_PAGE), StringComparison.OrdinalIgnoreCase));
    }
}
