using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class AuditLog : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
    public string? Ip { get; set; }
    public DateTime CreatedAt { get; set; }
}
