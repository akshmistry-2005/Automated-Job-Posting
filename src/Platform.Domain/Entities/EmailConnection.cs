using Platform.Domain.Common;
using Platform.Domain.Enums;

namespace Platform.Domain.Entities;

public sealed class EmailConnection : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public SmtpSecurityMode Security { get; set; } = SmtpSecurityMode.STARTTLS;
    public string Username { get; set; } = string.Empty;
    public string EncryptedPassword { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public DateTime? LastTestAt { get; set; }
    public bool? LastTestOk { get; set; }
}
