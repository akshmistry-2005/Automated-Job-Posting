using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MySqlConnector;
using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class CounterService : ICounterService
{
    private readonly PlatformDbContext _db;

    public CounterService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<long> NextAsync(long tenantId, string counterKey, CancellationToken ct = default)
    {
        var ownsTransaction = _db.Database.CurrentTransaction is null;
        IDbContextTransaction? tx = ownsTransaction
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct)
            : null;

        try
        {
            await _db.Database.ExecuteSqlRawAsync(
                "INSERT IGNORE INTO counters (tenant_id, counter_key, value) VALUES (@p0, @p1, 0)",
                [tenantId, counterKey],
                ct);

            var connection = _db.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(ct);
            }

            await using var cmd = connection.CreateCommand();
            cmd.Transaction = (_db.Database.CurrentTransaction?.GetDbTransaction());
            cmd.CommandText = "SELECT value FROM counters WHERE tenant_id = @tid AND counter_key = @key FOR UPDATE";
            cmd.Parameters.Add(new MySqlParameter("@tid", tenantId));
            cmd.Parameters.Add(new MySqlParameter("@key", counterKey));

            var current = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct), System.Globalization.CultureInfo.InvariantCulture);
            var next = current + 1;

            await _db.Database.ExecuteSqlRawAsync(
                "UPDATE counters SET value = @p0 WHERE tenant_id = @p1 AND counter_key = @p2",
                [next, tenantId, counterKey],
                ct);

            if (tx is not null)
            {
                await tx.CommitAsync(ct);
            }

            return next;
        }
        finally
        {
            if (tx is not null)
            {
                await tx.DisposeAsync();
            }
        }
    }
}
