using Platform.Domain.Common;
using Platform.Domain.Enums;

namespace Platform.Domain.Entities;

public sealed class EmailOutbox : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public EmailTemplateType EmailType { get; set; }
    public long? ApplicationId { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public EmailOutboxStatus Status { get; set; } = EmailOutboxStatus.Queued;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTime QueuedAt { get; set; }
    public DateTime NextAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}
