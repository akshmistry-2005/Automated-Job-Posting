using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    private readonly PlatformDbContext _db;

    public HealthController(PlatformDbContext db)
    {
        _db = db;
    }

    [HttpGet("/health")]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var dbHealthy = await _db.Database.CanConnectAsync(ct);
        int queued = 0;
        int sending = 0;
        int failed = 0;

        if (dbHealthy)
        {
            var counts = await _db.EmailOutbox
                .IgnoreQueryFilters()
                .Where(o => o.Status != EmailOutboxStatus.Sent)
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            queued = counts.FirstOrDefault(x => x.Status == EmailOutboxStatus.Queued)?.Count ?? 0;
            sending = counts.FirstOrDefault(x => x.Status == EmailOutboxStatus.Sending)?.Count ?? 0;
            failed = counts.FirstOrDefault(x => x.Status == EmailOutboxStatus.Failed)?.Count ?? 0;
        }

        var payload = new
        {
            status = dbHealthy ? "Healthy" : "Unhealthy",
            database = dbHealthy ? "Healthy" : "Unhealthy",
            queue = !dbHealthy ? "Unavailable" : (failed > 0 ? "Degraded" : "Ready"),
            outbox = new { queued, sending, failed }
        };

        return dbHealthy ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
