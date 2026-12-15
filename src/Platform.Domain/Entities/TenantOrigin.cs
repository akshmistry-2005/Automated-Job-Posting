using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class TenantOrigin : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string Origin { get; set; } = string.Empty;
}
