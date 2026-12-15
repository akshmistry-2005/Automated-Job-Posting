using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class LinkedInPostTemplate : EntityBase, ITenantOwned
{
    public long TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CaptionTemplate { get; set; } = string.Empty;
    public string ImageSvgTemplate { get; set; } = string.Empty;
    public string VisualConfigJson { get; set; } = "{}";
    public DateTime UpdatedAt { get; set; }
}
