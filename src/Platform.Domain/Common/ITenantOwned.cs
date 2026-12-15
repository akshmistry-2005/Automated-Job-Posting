namespace Platform.Domain.Common;

/// <summary>
/// Marker interface for entities scoped to a single tenant.
/// Every implementing entity receives an automatic EF Core global query filter on <see cref="TenantId"/>.
/// </summary>
public interface ITenantOwned
{
    long TenantId { get; set; }
}
