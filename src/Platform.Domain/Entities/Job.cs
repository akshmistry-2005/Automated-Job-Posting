using System.Globalization;
using Platform.Domain.Common;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Entities;

public sealed class Job : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string JobCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string YearsExperienceText { get; set; } = string.Empty;
    public int? ExpMin { get; set; }
    public int? ExpMax { get; set; }
    public int Vacancies { get; set; }
    public string SkillsJson { get; set; } = "[]";
    public string DescriptionHtml { get; set; } = string.Empty;
    public string DescriptionText { get; set; } = string.Empty;
    public string PlatformsJson { get; set; } = "[]";
    public DateOnly PostingDate { get; set; }
    public JobStatus Status { get; set; } = JobStatus.DRAFT;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static string FormatJobCode(long sequence, int padWidth)
    {
        var width = Math.Clamp(padWidth, 1, 10);
        return $"JOB{sequence.ToString(CultureInfo.InvariantCulture).PadLeft(width, '0')}";
    }

    public void Confirm(DateTime utcNow)
    {
        if (Status != JobStatus.DRAFT)
        {
            throw new DomainException("INVALID_TRANSITION", "Only draft jobs can be confirmed.", 409);
        }

        Status = JobStatus.OPEN;
        ConfirmedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void Close(DateTime utcNow)
    {
        if (Status != JobStatus.OPEN)
        {
            throw new DomainException("INVALID_TRANSITION", "Only open jobs can be closed.", 409);
        }

        Status = JobStatus.CLOSED;
        ClosedAt = utcNow;
        UpdatedAt = utcNow;
    }
}
