using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Application.Features.EvaluationAndOnboarding;

public sealed record EvaluationJobCardDto(
    long JobId,
    string JobCode,
    string JobTitle,
    JobStatus Status,
    int Vacancies,
    int InterviewScheduledCount,
    int HiredCount);

public sealed record EvaluationCandidateDto(
    long ApplicationId,
    string ApplicationCode,
    string FullName,
    string Email,
    decimal TotalExperienceYears,
    string Skills,
    ApplicationStatus Status,
    int? EvaluationRating,
    string? EvaluationNote);

public sealed record EvaluationJobDetailDto(
    long JobId,
    string JobCode,
    string JobTitle,
    int Vacancies,
    int HiredCount,
    bool VacancyWarning,
    IReadOnlyList<EvaluationCandidateDto> Candidates);

public sealed record SaveEvaluationNotesRequest(int? Rating, string? Note);

public sealed record PreviewOfferRequest(string JoiningDate, string Subject, string BodyHtml);

public sealed record PreviewOfferResultDto(string Subject, string BodyHtml);

public sealed record HireRequest(string JoiningDate, string Subject, string BodyHtml);

public sealed record HireResultDto(
    long ApplicationId,
    long OfferId,
    long OnboardingCaseId,
    ApplicationStatus Status,
    DateOnly JoiningDate,
    bool VacancyWarning,
    int HiredCount,
    int Vacancies);

public sealed record OnboardingCaseListItemDto(
    long Id,
    long ApplicationId,
    string ApplicationCode,
    string CandidateName,
    string JobCode,
    string JobTitle,
    DateOnly JoiningDate,
    int VerifiedCount,
    int TotalDocuments,
    OnboardingCaseStatus Status);

public sealed record OnboardingUploadedFileDto(
    long FileId,
    string OriginalName,
    string MimeType,
    long SizeBytes,
    DateTime CreatedAt);

public sealed record OnboardingDocumentDto(
    OnboardingDocType DocType,
    OnboardingDocStatus Status,
    string? Remark,
    string? VerifiedBy,
    DateTime? VerifiedAt,
    IReadOnlyList<OnboardingUploadedFileDto> Files);

public sealed record OnboardingCaseDetailDto(
    long Id,
    long ApplicationId,
    string ApplicationCode,
    string CandidateName,
    string CandidateEmail,
    string JobCode,
    string JobTitle,
    DateOnly JoiningDate,
    OnboardingCaseStatus Status,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    bool CanComplete,
    IReadOnlyList<OnboardingDocumentDto> Documents);

public sealed record UpdateOnboardingDocStatusRequest(OnboardingDocStatus Status, string? Remark);

public sealed record OnboardingFileUploadInput(string FileName, string ContentType, Stream Content);

public sealed record OnboardingFileDownloadDto(Stream Content, string MimeType, string FileName);

public interface IEvaluationAndOnboardingRepository
{
    Task<IReadOnlyList<EvaluationJobCardDto>> ListEvaluationJobsAsync(CancellationToken ct = default);
    Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default);
    Task<IReadOnlyList<DomainApplication>> ListInterviewScheduledForJobAsync(long jobId, CancellationToken ct = default);
    Task<int> CountHiredForJobAsync(long jobId, CancellationToken ct = default);
    Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default);
    Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default);
    Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default);
    Task<Offer?> GetOfferByApplicationIdAsync(long applicationId, CancellationToken ct = default);
    Task AddOfferAsync(Offer offer, CancellationToken ct = default);
    Task AddOutboxAsync(EmailOutbox outbox, CancellationToken ct = default);
    Task AddStatusHistoryAsync(ApplicationStatusHistory history, CancellationToken ct = default);
    Task<OnboardingCase?> GetOnboardingCaseByApplicationIdAsync(long applicationId, CancellationToken ct = default);
    Task<OnboardingCase?> GetOnboardingCaseByIdAsync(long caseId, CancellationToken ct = default);
    Task AddOnboardingCaseAsync(OnboardingCase onboardingCase, CancellationToken ct = default);
    Task<IReadOnlyList<OnboardingDocument>> GetDocumentsForCaseAsync(long caseId, CancellationToken ct = default);
    Task AddOnboardingDocumentsAsync(IEnumerable<OnboardingDocument> docs, CancellationToken ct = default);
    Task<OnboardingDocument?> GetDocumentAsync(long caseId, OnboardingDocType docType, CancellationToken ct = default);
    Task<int> CountFilesForDocumentAsync(long documentId, CancellationToken ct = default);
    Task AddFileRecordAsync(FileRecord file, CancellationToken ct = default);
    Task AddDocumentFileLinkAsync(OnboardingDocumentFile link, CancellationToken ct = default);
    Task<IReadOnlyList<OnboardingCaseListItemDto>> ListOnboardingCasesAsync(CancellationToken ct = default);
    Task<OnboardingCaseDetailDto?> GetOnboardingCaseDetailAsync(long caseId, CancellationToken ct = default);
    Task<FileRecord?> GetOnboardingFileForCaseAsync(long caseId, long fileId, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IEvaluationService
{
    Task<IReadOnlyList<EvaluationJobCardDto>> ListEvaluationJobsAsync(CancellationToken ct = default);
    Task<EvaluationJobDetailDto> GetJobEvaluationAsync(long jobId, CancellationToken ct = default);
    Task<EvaluationCandidateDto> SaveEvaluationNotesAsync(long applicationId, SaveEvaluationNotesRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<PreviewOfferResultDto> PreviewOfferAsync(long applicationId, PreviewOfferRequest request, CancellationToken ct = default);
    Task<HireResultDto> HireAsync(long applicationId, HireRequest request, string actor, string? ip, CancellationToken ct = default);
}

public interface IOnboardingService
{
    Task<IReadOnlyList<OnboardingCaseListItemDto>> ListCasesAsync(CancellationToken ct = default);
    Task<OnboardingCaseDetailDto> GetCaseDetailAsync(long caseId, CancellationToken ct = default);
    Task<OnboardingDocumentDto> UploadDocumentFileAsync(long caseId, OnboardingDocType docType, OnboardingFileUploadInput input, string actor, string? ip, CancellationToken ct = default);
    Task<OnboardingDocumentDto> UpdateDocumentStatusAsync(long caseId, OnboardingDocType docType, UpdateOnboardingDocStatusRequest request, string actor, string? ip, CancellationToken ct = default);
    Task<OnboardingFileDownloadDto> DownloadFileAsync(long caseId, long fileId, CancellationToken ct = default);
    Task<OnboardingCaseDetailDto> CompleteCaseAsync(long caseId, string actor, string? ip, CancellationToken ct = default);
}
