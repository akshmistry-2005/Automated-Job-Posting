using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class Offer : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long ApplicationId { get; set; }
    public DateOnly JoiningDate { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public long? OutboxId { get; set; }
    public DateTime SentAt { get; set; }
}
