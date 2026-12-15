using System.Globalization;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Setup;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Features.EvaluationAndOnboarding;

public sealed class OnboardingService : IOnboardingService
{
    private const long MaxOnboardingFileBytes = 5 * 1024 * 1024;
    private const int MaxFilesPerDocument = 5;

    private readonly IEvaluationAndOnboardingRepository _repository;
    private readonly IFileStore _fileStore;
    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogger _auditLogger;
    private readonly IClock _clock;

    public OnboardingService(
        IEvaluationAndOnboardingRepository repository,
        IFileStore fileStore,
        ITenantContext tenantContext,
        IAuditLogger auditLogger,
        IClock clock)
    {
        _repository = repository;
        _fileStore = fileStore;
        _tenantContext = tenantContext;
        _auditLogger = auditLogger;
        _clock = clock;
    }

    public Task<IReadOnlyList<OnboardingCaseListItemDto>> ListCasesAsync(CancellationToken ct = default) =>
        _repository.ListOnboardingCasesAsync(ct);

    public async Task<OnboardingCaseDetailDto> GetCaseDetailAsync(long caseId, CancellationToken ct = default) =>
        await _repository.GetOnboardingCaseDetailAsync(caseId, ct)
        ?? throw new DomainException("ONBOARDING_CASE_NOT_FOUND", "Onboarding case was not found.", 404);

    public async Task<OnboardingDocumentDto> UploadDocumentFileAsync(
        long caseId,
        OnboardingDocType docType,
        OnboardingFileUploadInput input,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var onboardingCase = await _repository.GetOnboardingCaseByIdAsync(caseId, ct)
            ?? throw new DomainException("ONBOARDING_CASE_NOT_FOUND", "Onboarding case was not found.", 404);

        if (onboardingCase.Status == OnboardingCaseStatus.Completed)
        {
            throw new DomainException("INVALID_STATE", "Cannot upload documents after onboarding is completed.", 409);
        }

        var doc = await _repository.GetDocumentAsync(caseId, docType, ct)
            ?? throw new DomainException("DOCUMENT_NOT_FOUND", "Onboarding document row was not found.", 404);

        var currentCount = await _repository.CountFilesForDocumentAsync(doc.Id, ct);
        if (currentCount >= MaxFilesPerDocument)
        {
            throw new DomainException(
                "MAX_FILES_REACHED",
                "A maximum of 5 files can be uploaded per document.",
                409);
        }

        await using var buffer = new MemoryStream();
        await input.Content.CopyToAsync(buffer, ct);
        if (buffer.Length == 0)
        {
            throw new DomainException("VALIDATION_ERROR", "Uploaded file cannot be empty.", 400);
        }

        if (buffer.Length > MaxOnboardingFileBytes)
        {
            throw new DomainException("FILE_TOO_LARGE", "Document file exceeds the 5 MB limit.", 413);
        }

        var bytes = buffer.ToArray();
        var headerLen = Math.Min(bytes.Length, 16);
        if (!FileSignatureChecker.IsValidSignature(FilePurpose.ONBOARDING_DOC, input.FileName, input.ContentType, bytes.AsSpan(0, headerLen)))
        {
            throw new DomainException("UNSUPPORTED_FILE_TYPE", "File must be a valid PDF, PNG, or JPEG.", 415);
        }

        buffer.Position = 0;
        var stored = await _fileStore.SaveAsync(tenantId, FilePurpose.ONBOARDING_DOC, buffer, ct);

        var fileRecord = new FileRecord
        {
            TenantId = tenantId,
            Purpose = FilePurpose.ONBOARDING_DOC,
            StorageKey = stored.StorageKey,
            OriginalName = Path.GetFileName(input.FileName),
            MimeType = input.ContentType.Trim().ToLowerInvariant(),
            SizeBytes = stored.SizeBytes,
            Sha256 = stored.Sha256,
            CreatedAt = _clock.UtcNow
        };
        await _repository.AddFileRecordAsync(fileRecord, ct);
        await _repository.SaveChangesAsync(ct);

        await _repository.AddDocumentFileLinkAsync(new OnboardingDocumentFile
        {
            TenantId = tenantId,
            DocumentId = doc.Id,
            FileId = fileRecord.Id
        }, ct);

        doc.OnFileUploaded();
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "ONBOARDING_FILE_UPLOADED",
            "OnboardingDocument",
            doc.Id.ToString(CultureInfo.InvariantCulture),
            new { docType = docType.ToString(), fileId = fileRecord.Id },
            ip,
            ct);

        var detail = await GetCaseDetailAsync(caseId, ct);
        return detail.Documents.First(d => d.DocType == docType);
    }

    public async Task<OnboardingDocumentDto> UpdateDocumentStatusAsync(
        long caseId,
        OnboardingDocType docType,
        UpdateOnboardingDocStatusRequest request,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var onboardingCase = await _repository.GetOnboardingCaseByIdAsync(caseId, ct)
            ?? throw new DomainException("ONBOARDING_CASE_NOT_FOUND", "Onboarding case was not found.", 404);

        if (onboardingCase.Status == OnboardingCaseStatus.Completed)
        {
            throw new DomainException("INVALID_STATE", "Cannot modify documents after onboarding is completed.", 409);
        }

        var doc = await _repository.GetDocumentAsync(caseId, docType, ct)
            ?? throw new DomainException("DOCUMENT_NOT_FOUND", "Onboarding document was not found.", 404);

        doc.SetStatus(request.Status, request.Remark, actor, _clock.UtcNow);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "ONBOARDING_DOCUMENT_STATUS_UPDATED",
            "OnboardingDocument",
            doc.Id.ToString(CultureInfo.InvariantCulture),
            new { docType = docType.ToString(), status = doc.Status.ToString() },
            ip,
            ct);

        var detail = await GetCaseDetailAsync(caseId, ct);
        return detail.Documents.FirstOrDefault(d => d.DocType == docType)
            ?? new OnboardingDocumentDto(doc.DocType, doc.Status, doc.Remark, doc.VerifiedBy, doc.VerifiedAt, []);
    }

    public async Task<OnboardingFileDownloadDto> DownloadFileAsync(
        long caseId,
        long fileId,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var file = await _repository.GetOnboardingFileForCaseAsync(caseId, fileId, ct)
            ?? throw new DomainException("FILE_NOT_FOUND", "Onboarding file was not found.", 404);

        var stream = await _fileStore.OpenReadAsync(file.StorageKey, ct)
            ?? throw new DomainException("FILE_NOT_FOUND", "Onboarding file content was not found.", 404);

        return new OnboardingFileDownloadDto(stream, file.MimeType, file.OriginalName);
    }

    public async Task<OnboardingCaseDetailDto> CompleteCaseAsync(
        long caseId,
        string actor,
        string? ip,
        CancellationToken ct = default)
    {
        _ = RequireTenantId();
        var onboardingCase = await _repository.GetOnboardingCaseByIdAsync(caseId, ct)
            ?? throw new DomainException("ONBOARDING_CASE_NOT_FOUND", "Onboarding case was not found.", 404);

        var docs = await _repository.GetDocumentsForCaseAsync(caseId, ct);
        onboardingCase.Complete(docs, _clock.UtcNow);
        await _repository.SaveChangesAsync(ct);

        await _auditLogger.LogAsync(
            actor,
            "ONBOARDING_COMPLETED",
            "OnboardingCase",
            onboardingCase.Id.ToString(CultureInfo.InvariantCulture),
            null,
            ip,
            ct);

        return await GetCaseDetailAsync(caseId, ct);
    }

    private long RequireTenantId() =>
        _tenantContext.TenantId
        ?? throw new DomainException("TENANT_NOT_FOUND", "Tenant was not found.", 404);
}
