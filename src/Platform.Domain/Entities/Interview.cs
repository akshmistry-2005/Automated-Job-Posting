using Platform.Domain.Common;
using Platform.Domain.Enums;

namespace Platform.Domain.Entities;

public sealed class Interview : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long JobId { get; set; }
    public InterviewMode Mode { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string? Address { get; set; }
    public string? MeetingLink { get; set; }
    public string? GoogleEventId { get; set; }
    public DateTime CreatedAt { get; set; }
}
