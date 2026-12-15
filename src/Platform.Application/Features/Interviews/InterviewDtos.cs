using System.Text.Json.Serialization;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.Interviews;

public sealed record GoogleConnectionStatusDto(
    [property: JsonPropertyName("oauthConfigured")] bool OAuthConfigured,
    bool Connected,
    string? AccountEmail,
    DateTime? ConnectedAt);

public sealed record GoogleConnectUrlDto(string AuthorizationUrl);

public sealed record ScheduleInterviewRequest(
    IReadOnlyList<long> ApplicationIds,
    InterviewMode Mode,
    string InterviewDate,
    string StartTimeIst,
    string EndTimeIst,
    string? Address,
    string? MeetingLink,
    string Subject,
    string BodyHtml);

public sealed record PreviewInterviewEmailRequest(
    long ApplicationId,
    InterviewMode Mode,
    string InterviewDate,
    string StartTimeIst,
    string EndTimeIst,
    string? Address,
    string? MeetingLink,
    string Subject,
    string BodyHtml);

public sealed record PreviewInterviewResultDto(string Subject, string BodyHtml);

public sealed record ScheduleInterviewResultDto(
    long InterviewId,
    long JobId,
    InterviewMode Mode,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string? Address,
    string? MeetingLink,
    string? GoogleEventId,
    int EmailsQueued);

public sealed record InterviewScheduleCandidateDto(
    long ApplicationId,
    string ApplicationCode,
    string FullName,
    string Email,
    ApplicationStatus Status);

public sealed record InterviewScheduleItemDto(
    long Id,
    long JobId,
    string JobCode,
    string JobTitle,
    InterviewMode Mode,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string DateIst,
    string TimeIst,
    string? Address,
    string? MeetingLink,
    IReadOnlyList<InterviewScheduleCandidateDto> Candidates);

public interface IGoogleAndInterviewRepository
{
    Task<GoogleConnection?> GetGoogleConnectionAsync(CancellationToken ct = default);
    Task<GoogleConnection?> GetGoogleConnectionForTenantAsync(long tenantId, CancellationToken ct = default);
    Task UpsertGoogleConnectionAsync(GoogleConnection connection, CancellationToken ct = default);
    Task DeleteGoogleConnectionAsync(GoogleConnection connection, CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default);
    Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<IReadOnlyList<DomainApplication>> GetApplicationsByIdsForJobAsync(long jobId, IReadOnlyList<long> applicationIds, CancellationToken ct = default);
    Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default);
    Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default);
    Task AddInterviewAsync(Interview interview, CancellationToken ct = default);
    Task AddInterviewCandidatesAsync(IEnumerable<InterviewCandidate> rows, CancellationToken ct = default);
    Task AddOutboxAsync(IEnumerable<EmailOutbox> rows, CancellationToken ct = default);
    Task AddStatusHistoriesAsync(IEnumerable<ApplicationStatusHistory> rows, CancellationToken ct = default);
    Task<IReadOnlyList<InterviewScheduleItemDto>> ListInterviewScheduleAsync(CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IGoogleConnectionService
{
    Task<GoogleConnectionStatusDto> GetStatusAsync(CancellationToken ct = default);
    Task<GoogleConnectUrlDto> CreateConnectUrlAsync(string actor, string? ip, CancellationToken ct = default);
    Task<GoogleConnectionStatusDto> HandleCallbackAsync(string code, string state, CancellationToken ct = default);
    Task DisconnectAsync(string actor, string? ip, CancellationToken ct = default);
}

public interface IInterviewService
{
    Task<PreviewInterviewResultDto> PreviewInterviewEmailAsync(long jobId, PreviewInterviewEmailRequest request, CancellationToken ct = default);
    Task<ScheduleInterviewResultDto> ScheduleInterviewAsync(long jobId, ScheduleInterviewRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<IReadOnlyList<InterviewScheduleItemDto>> ListScheduleAsync(CancellationToken ct = default);
}
