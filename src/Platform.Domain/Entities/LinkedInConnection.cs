using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class LinkedInConnection : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string MemberId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? AccountEmail { get; set; }
    public string EncryptedAccessToken { get; set; } = string.Empty;
    public string? EncryptedRefreshToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }
    public DateTime ConnectedAt { get; set; }
}
