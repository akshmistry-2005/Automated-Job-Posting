using Platform.Domain.Common;
using Platform.Domain.Enums;

namespace Platform.Domain.Entities;

public sealed class EmailTemplate : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public EmailTemplateType TemplateType { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
