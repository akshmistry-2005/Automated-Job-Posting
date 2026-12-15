using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class GoogleConnection : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string AccountEmail { get; set; } = string.Empty;
    public string EncryptedRefreshToken { get; set; } = string.Empty;
    public DateTime ConnectedAt { get; set; }
}
