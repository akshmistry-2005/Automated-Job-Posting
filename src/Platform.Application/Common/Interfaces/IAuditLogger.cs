namespace Platform.Application.Common.Interfaces;

public interface IAuditLogger
{
    Task LogAsync(
        string actor,
        string action,
        string entityType,
        string entityId,
        object? details = null,
        string? ip = null,
        CancellationToken ct = default);
}
