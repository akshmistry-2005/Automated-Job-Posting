using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class TenantSetting : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string HrName { get; set; } = string.Empty;
    public string HrEmail { get; set; } = string.Empty;
    public long? LogoFileId { get; set; }
    public string CareerSiteBaseUrl { get; set; } = string.Empty;
}
