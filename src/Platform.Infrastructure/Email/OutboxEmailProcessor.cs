using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Infrastructure.Persistence;

namespace Platform.Infrastructure.Email;

public sealed class OutboxEmailProcessor
{
    public const int MaxAttempts = 3;

    private readonly PlatformDbContext _db;
    private readonly ISecretEncryptionService _encryption;
    private readonly IEmailSender _sender;
    private readonly IClock _clock;
    private readonly ILogger<OutboxEmailProcessor> _logger;

    public OutboxEmailProcessor(
        PlatformDbContext db,
        ISecretEncryptionService encryption,
        IEmailSender sender,
        IClock clock,
        ILogger<OutboxEmailProcessor> logger)
    {
        _db = db;
        _encryption = encryption;
        _sender = sender;
        _clock = clock;
        _logger = logger;
    }

    public async Task<int> ProcessBatchAsync(int batchSize = 20, TimeSpan? perTenantDelay = null, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        List<EmailOutbox> dueRows;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        dueRows = await _db.EmailOutbox
            .FromSqlInterpolated($@"
                SELECT * FROM email_outbox
                WHERE status = 'Queued' AND next_attempt_at <= {now}
                ORDER BY queued_at ASC, id ASC
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED")
            .IgnoreQueryFilters()
            .ToListAsync(ct);

        if (dueRows.Count == 0)
        {
            await tx.CommitAsync(ct);
            return 0;
        }

        foreach (var row in dueRows)
        {
            row.Status = EmailOutboxStatus.Sending;
        }

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var connCache = new Dictionary<long, EmailConnection?>();
        var lastTenantSend = new Dictionary<long, DateTime>();
        var processed = 0;

        foreach (var row in dueRows)
        {
            processed++;
            var alreadySentDuplicate = !string.IsNullOrWhiteSpace(row.IdempotencyKey) &&
                await _db.EmailOutbox.IgnoreQueryFilters()
                    .AnyAsync(o => o.Id != row.Id
                                && o.TenantId == row.TenantId
                                && o.IdempotencyKey == row.IdempotencyKey
                                && o.Status == EmailOutboxStatus.Sent, ct);

            if (alreadySentDuplicate || row.SentAt is not null)
            {
                row.Status = EmailOutboxStatus.Sent;
                row.SentAt ??= _clock.UtcNow;
                row.LastError = null;
                await _db.SaveChangesAsync(ct);
                continue;
            }

            if (perTenantDelay is { TotalMilliseconds: > 0 } delay &&
                lastTenantSend.TryGetValue(row.TenantId, out _))
            {
                await Task.Delay(delay, ct);
            }

            if (!connCache.TryGetValue(row.TenantId, out var conn))
            {
                conn = await _db.EmailConnections.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(c => c.TenantId == row.TenantId, ct);
                connCache[row.TenantId] = conn;
            }

            if (conn is null)
            {
                MarkFailure(row, "SMTP connection is not configured for tenant.");
                await _db.SaveChangesAsync(ct);
                continue;
            }

            try
            {
                var password = string.IsNullOrEmpty(conn.EncryptedPassword)
                    ? string.Empty
                    : _encryption.Decrypt(conn.EncryptedPassword);

                var smtp = new EmailSmtpSettings(
                    conn.Host,
                    conn.Port,
                    conn.Security,
                    conn.Username,
                    password,
                    conn.FromName,
                    conn.FromAddress);

                await _sender.SendAsync(smtp, row.ToEmail, row.Subject, row.BodyHtml, ct);
                row.Attempts += 1;
                row.Status = EmailOutboxStatus.Sent;
                row.SentAt = _clock.UtcNow;
                row.LastError = null;
                lastTenantSend[row.TenantId] = _clock.UtcNow;

                _logger.LogInformation(
                    "Sent outbox email {OutboxId} for tenant {TenantId} ({EmailType}, attempts={Attempts}).",
                    row.Id,
                    row.TenantId,
                    row.EmailType,
                    row.Attempts);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                MarkFailure(row, ex.Message);
                _logger.LogWarning(
                    ex,
                    "Failed outbox email {OutboxId} for tenant {TenantId} ({EmailType}, attempts={Attempts}, status={Status}).",
                    row.Id,
                    row.TenantId,
                    row.EmailType,
                    row.Attempts,
                    row.Status);
            }

            await _db.SaveChangesAsync(ct);
        }

        return processed;
    }

    public static DateTime ComputeNextAttemptAt(DateTime utcNow, int attempts)
    {
        var delaySeconds = Math.Pow(2, Math.Max(0, attempts - 1)) * 10d;
        return utcNow.AddSeconds(delaySeconds);
    }

    private void MarkFailure(EmailOutbox row, string errorMessage)
    {
        row.Attempts += 1;
        row.LastError = errorMessage.Length > 2000 ? errorMessage[..2000] : errorMessage;

        if (row.Attempts >= MaxAttempts)
        {
            row.Status = EmailOutboxStatus.Failed;
        }
        else
        {
            row.Status = EmailOutboxStatus.Queued;
            row.NextAttemptAt = ComputeNextAttemptAt(_clock.UtcNow, row.Attempts);
        }
    }
}
