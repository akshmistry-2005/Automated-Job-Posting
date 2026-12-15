using Platform.Domain.Common;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Entities;

public sealed class OnboardingCase : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long ApplicationId { get; set; }
    public OnboardingCaseStatus Status { get; set; } = OnboardingCaseStatus.InProgress;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public static bool CanComplete(IReadOnlyCollection<OnboardingDocument> documents) =>
        documents.Count >= 3 &&
        documents.All(d => d.Status is OnboardingDocStatus.Verified or OnboardingDocStatus.NotApplicable);

    public void Complete(IReadOnlyCollection<OnboardingDocument> documents, DateTime utcNow)
    {
        if (!CanComplete(documents))
        {
            throw new DomainException(
                "DOCUMENTS_INCOMPLETE",
                "All three onboarding documents must be Verified or Not Applicable before completing onboarding.",
                409);
        }

        Status = OnboardingCaseStatus.Completed;
        CompletedAt = utcNow;
    }
}

public sealed class OnboardingDocument : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long CaseId { get; set; }
    public OnboardingDocType DocType { get; set; }
    public OnboardingDocStatus Status { get; set; } = OnboardingDocStatus.Pending;
    public string? Remark { get; set; }
    public string? VerifiedBy { get; set; }
    public DateTime? VerifiedAt { get; set; }

    public void SetStatus(OnboardingDocStatus newStatus, string? remark, string actor, DateTime utcNow)
    {
        if (newStatus == OnboardingDocStatus.Rejected && string.IsNullOrWhiteSpace(remark))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "A remark is required when rejecting an onboarding document.",
                400,
                new Dictionary<string, string[]> { ["remark"] = ["Remark is required when rejecting a document."] });
        }

        Status = newStatus;
        Remark = string.IsNullOrWhiteSpace(remark) ? null : remark.Trim();

        if (newStatus is OnboardingDocStatus.Verified or OnboardingDocStatus.NotApplicable)
        {
            VerifiedBy = actor;
            VerifiedAt = utcNow;
        }
        else
        {
            VerifiedBy = null;
            VerifiedAt = null;
        }
    }

    public void OnFileUploaded()
    {
        if (Status == OnboardingDocStatus.Rejected)
        {
            Status = OnboardingDocStatus.Pending;
            VerifiedBy = null;
            VerifiedAt = null;
        }
    }
}

public sealed class OnboardingDocumentFile : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long DocumentId { get; set; }
    public long FileId { get; set; }
}
