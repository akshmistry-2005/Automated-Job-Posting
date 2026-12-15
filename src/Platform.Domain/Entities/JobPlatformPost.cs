using Platform.Domain.Common;
using Platform.Domain.Enums;

namespace Platform.Domain.Entities;

public sealed class JobPlatformPost : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public long JobId { get; set; }
    public JobPlatform Platform { get; set; }
    public PlatformPostStatus Status { get; set; }
    public string? ExternalUrl { get; set; }
    public string? LastError { get; set; }
    public DateTime? PostedAt { get; set; }
}
