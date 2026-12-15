using System.Text.Json;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class AuditLogger : IAuditLogger
{
    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IClock _clock;

    public AuditLogger(PlatformDbContext db, ITenantContext tenantContext, IClock clock)
    {
        _db = db;
        _tenantContext = tenantContext;
        _clock = clock;
    }

    public async Task LogAsync(
        string actor,
        string action,
        string entityType,
        string entityId,
        object? details = null,
        string? ip = null,
        CancellationToken ct = default)
    {
        if (_tenantContext.TenantId is not long tenantId)
        {
            return;
        }

        var entry = new AuditLog
        {
            TenantId = tenantId,
            Actor = actor,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            Ip = ip,
            CreatedAt = _clock.UtcNow
        };

        _db.AuditLogs.Add(entry);
        await _db.SaveChangesAsync(ct);
    }
}
