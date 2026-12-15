using System.Globalization;
using Platform.Domain.Common;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Entities;

public sealed class Application : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long JobId { get; set; }
    public string ApplicationCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EmailNormalized { get; set; } = string.Empty;
    public decimal TotalExperienceYears { get; set; }
    public string SkillsText { get; set; } = string.Empty;
    public long ResumeFileId { get; set; }
    public long CoverLetterFileId { get; set; }
    public DateTime ConsentAcceptedAt { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;
    public string SourceLabel { get; set; } = "Career Website";
    public string? UtmSource { get; set; }
    public string? UtmMedium { get; set; }
    public string? UtmCampaign { get; set; }
    public int? EvaluationRating { get; set; }
    public string? EvaluationNote { get; set; }
    public DateTime CreatedAt { get; set; }

    public static string FormatApplicationCode(int year, long sequence) =>
        $"APP-{year:D4}-{sequence.ToString(CultureInfo.InvariantCulture).PadLeft(4, '0')}";

    public static string DeriveSourceLabel(string? utmSource)
    {
        var normalized = utmSource?.Trim().ToLowerInvariant();
        return normalized switch
        {
            "linkedin" => "LinkedIn",
            "naukri" => "Naukri.com",
            _ => "Career Website"
        };
    }

    public ApplicationStatus Shortlist()
    {
        if (Status != ApplicationStatus.Applied)
        {
            throw new DomainException("INVALID_TRANSITION", $"Cannot shortlist application from status {Status}.", 409);
        }

        var previous = Status;
        Status = ApplicationStatus.Shortlisted;
        return previous;
    }

    public ApplicationStatus MarkInterviewScheduled()
    {
        if (Status is not (ApplicationStatus.Shortlisted or ApplicationStatus.InterviewScheduled))
        {
            throw new DomainException("INVALID_TRANSITION", $"Cannot schedule interview from status {Status}.", 409);
        }

        var previous = Status;
        Status = ApplicationStatus.InterviewScheduled;
        return previous;
    }

    public ApplicationStatus Hire()
    {
        if (Status != ApplicationStatus.InterviewScheduled)
        {
            throw new DomainException("INVALID_TRANSITION", $"Cannot hire application from status {Status}.", 409);
        }

        var previous = Status;
        Status = ApplicationStatus.Hired;
        return previous;
    }

    public ApplicationStatus Reject()
    {
        if (Status is ApplicationStatus.Hired or ApplicationStatus.Rejected)
        {
            throw new DomainException("INVALID_TRANSITION", $"Cannot reject application from terminal status {Status}.", 409);
        }

        var previous = Status;
        Status = ApplicationStatus.Rejected;
        return previous;
    }
}
