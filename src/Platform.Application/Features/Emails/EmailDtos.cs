using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Emails;

public sealed record EmailConnectionDto(
    bool Configured,
    string Host,
    int Port,
    SmtpSecurityMode Security,
    string Username,
    bool HasPassword,
    string FromName,
    string FromAddress,
    DateTime? LastTestAt,
    bool? LastTestOk);

public sealed record UpsertEmailConnectionRequest(
    string Host,
    int Port,
    SmtpSecurityMode Security,
    string Username,
    string? Password,
    string FromName,
    string FromAddress);

public sealed record SendTestEmailResultDto(bool Ok, string? Error);

public sealed record SetupChecklistDto(
    bool EmailConfigured,
    bool TemplatesConfigured,
    bool GoogleConfigured);

public sealed record PlaceholderInfoDto(string Token, string FilledFrom, string Example);

public sealed record EmailTemplateDto(
    EmailTemplateType TemplateType,
    string Name,
    string Subject,
    string BodyHtml,
    DateTime UpdatedAt);

public sealed record UpdateEmailTemplateRequest(string Name, string Subject, string BodyHtml);

public sealed record PreviewEmailResultDto(string Subject, string BodyHtml);

public sealed record SendShortlistEmailRequest(
    IReadOnlyList<long> ApplicationIds,
    string Subject,
    string BodyHtml);

public sealed record PreviewBulkEmailRequest(long ApplicationId, string Subject, string BodyHtml);

public sealed record EmailLogItemDto(
    long Id,
    EmailTemplateType EmailType,
    long? ApplicationId,
    string ToEmail,
    string Subject,
    EmailOutboxStatus Status,
    int Attempts,
    string? LastError,
    DateTime QueuedAt,
    DateTime? SentAt);

public interface ITemplateRenderer
{
    IReadOnlyList<PlaceholderInfoDto> GetAllowedPlaceholders();
    IReadOnlyList<string> FindUnknownTokens(string templateText);
    string Render(string templateText, IReadOnlyDictionary<string, string?> values, bool htmlEncodeValues = true);
    string WrapInBrandedLayout(string bodyHtml, TenantSetting settings);
}

public interface IEmailRepository
{
    Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default);
    Task<EmailConnection?> GetEmailConnectionForTenantAsync(long tenantId, CancellationToken ct = default);
    Task UpsertEmailConnectionAsync(EmailConnection connection, CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsForTenantAsync(long tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken ct = default);
    Task<EmailTemplate?> GetTemplateAsync(EmailTemplateType type, CancellationToken ct = default);
    Task AddTemplatesAsync(IEnumerable<EmailTemplate> templates, CancellationToken ct = default);
    Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<IReadOnlyList<DomainApplication>> GetApplicationsByIdsForJobAsync(long jobId, IReadOnlyList<long> applicationIds, CancellationToken ct = default);
    Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default);
    Task AddOutboxAsync(IEnumerable<EmailOutbox> rows, CancellationToken ct = default);
    Task<IReadOnlyList<EmailOutbox>> ListOutboxAsync(CancellationToken ct = default);
    Task<EmailOutbox?> GetOutboxByIdAsync(long id, CancellationToken ct = default);
    Task<bool> HasGoogleConnectionAsync(CancellationToken ct = default) => Task.FromResult(false);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IEmailService
{
    Task<EmailConnectionDto> GetEmailConnectionAsync(CancellationToken ct = default);
    Task<EmailConnectionDto> SaveEmailConnectionAsync(UpsertEmailConnectionRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<SendTestEmailResultDto> SendTestEmailAsync(string actor, string? ip, CancellationToken ct = default);
    Task<SetupChecklistDto> GetChecklistAsync(CancellationToken ct = default);
    IReadOnlyList<PlaceholderInfoDto> GetPlaceholders();
    Task<IReadOnlyList<EmailTemplateDto>> ListTemplatesAsync(CancellationToken ct = default);
    Task<EmailTemplateDto> GetTemplateAsync(EmailTemplateType type, CancellationToken ct = default);
    Task<EmailTemplateDto> UpdateTemplateAsync(EmailTemplateType type, UpdateEmailTemplateRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<PreviewEmailResultDto> PreviewTemplateWithSampleAsync(EmailTemplateType type, UpdateEmailTemplateRequest? draft = null, CancellationToken ct = default);
    Task<PreviewEmailResultDto> PreviewShortlistEmailAsync(long jobId, PreviewBulkEmailRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<EmailLogItemDto>> SendShortlistEmailsAsync(long jobId, SendShortlistEmailRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<IReadOnlyList<EmailLogItemDto>> ListEmailLogAsync(CancellationToken ct = default);
    Task<EmailLogItemDto> RetryEmailAsync(long outboxId, string actor, string? ip, CancellationToken ct = default);
    Task EnqueueApplicantConfirmationAsync(DomainApplication application, Job job, CancellationToken ct = default);
}
