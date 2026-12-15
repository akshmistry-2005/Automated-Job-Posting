using Platform.Domain.Common;

namespace Platform.Domain.Entities;

public sealed class Tenant : EntityBase
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int JobIdPadWidth { get; set; } = 4;
}
