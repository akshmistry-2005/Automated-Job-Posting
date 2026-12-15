using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class User : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}
