using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class InterviewCandidate : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long InterviewId { get; set; }
    public long ApplicationId { get; set; }
    public long? OutboxId { get; set; }
}
