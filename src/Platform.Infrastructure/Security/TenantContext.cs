using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Security;

public sealed class TenantContext : ITenantContext
{
    public long? TenantId { get; private set; }
    public string? TenantSlug { get; private set; }

    public void SetTenant(long tenantId, string slug)
    {
        TenantId = tenantId;
        TenantSlug = slug;
    }

    public void Clear()
    {
        TenantId = null;
        TenantSlug = null;
    }
}
