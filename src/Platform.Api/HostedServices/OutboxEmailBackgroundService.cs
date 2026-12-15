using Platform.Infrastructure.Email;

namespace Platform.Api.HostedServices;

public sealed class OutboxEmailBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxEmailBackgroundService> _logger;
    private readonly TimeSpan _pollInterval;
    private readonly TimeSpan _perTenantDelay;

    public OutboxEmailBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<OutboxEmailBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var pollMs = int.TryParse(configuration["Email:OutboxPollMs"], out var p) && p > 0 ? p : 3000;
        var pacingPerSec = int.TryParse(configuration["Email:PacingPerSecond"], out var r) && r > 0 ? r : 2;
        _pollInterval = TimeSpan.FromMilliseconds(pollMs);
        _perTenantDelay = TimeSpan.FromMilliseconds(1000.0 / pacingPerSec);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxEmailProcessor>();
                await processor.ProcessBatchAsync(20, _perTenantDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception while polling email_outbox.");
            }

            try
            {
                await Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
