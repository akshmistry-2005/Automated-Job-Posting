namespace Platform.Application.Common.Interfaces;

public interface ITenantContext
{
    long? TenantId { get; }
    string? TenantSlug { get; }
    void SetTenant(long tenantId, string slug);
    void Clear();
}
