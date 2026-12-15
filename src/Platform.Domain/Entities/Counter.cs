using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class Counter : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string CounterKey { get; set; } = string.Empty;
    public long Value { get; set; }
}
