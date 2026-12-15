using Microsoft.EntityFrameworkCore;
using Platform.Application.Features.Emails;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using DomainApplication = Platform.Domain.Entities.Application;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class EmailRepository : IEmailRepository
{
    private readonly PlatformDbContext _db;

    public EmailRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public Task<EmailConnection?> GetEmailConnectionAsync(CancellationToken ct = default) =>
        _db.EmailConnections.FirstOrDefaultAsync(ct);

    public Task<EmailConnection?> GetEmailConnectionForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.EmailConnections.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public Task UpsertEmailConnectionAsync(EmailConnection connection, CancellationToken ct = default)
    {
        if (connection.Id == 0)
        {
            _db.EmailConnections.Add(connection);
        }
        else
        {
            _db.EmailConnections.Update(connection);
        }

        return Task.CompletedTask;
    }

    public Task<TenantSetting?> GetTenantSettingsAsync(CancellationToken ct = default) =>
        _db.TenantSettings.FirstOrDefaultAsync(ct);

    public Task<TenantSetting?> GetTenantSettingsForTenantAsync(long tenantId, CancellationToken ct = default) =>
        _db.TenantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);

    public async Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken ct = default) =>
        await _db.EmailTemplates.OrderBy(t => t.TemplateType).ToListAsync(ct);

    public Task<EmailTemplate?> GetTemplateAsync(EmailTemplateType type, CancellationToken ct = default) =>
        _db.EmailTemplates.FirstOrDefaultAsync(t => t.TemplateType == type, ct);

    public Task AddTemplatesAsync(IEnumerable<EmailTemplate> templates, CancellationToken ct = default)
    {
        _db.EmailTemplates.AddRange(templates);
        return Task.CompletedTask;
    }

    public Task<Job?> GetJobByIdAsync(long jobId, CancellationToken ct = default) =>
        _db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId, ct);

    public async Task<IReadOnlyList<DomainApplication>> GetApplicationsByIdsForJobAsync(
        long jobId,
        IReadOnlyList<long> applicationIds,
        CancellationToken ct = default) =>
        await _db.Applications
            .Where(a => a.JobId == jobId && applicationIds.Contains(a.Id))
            .OrderBy(a => a.Id)
            .ToListAsync(ct);

    public Task<DomainApplication?> GetApplicationByIdAsync(long applicationId, CancellationToken ct = default) =>
        _db.Applications.FirstOrDefaultAsync(a => a.Id == applicationId, ct);

    public Task AddOutboxAsync(IEnumerable<EmailOutbox> rows, CancellationToken ct = default)
    {
        _db.EmailOutbox.AddRange(rows);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<EmailOutbox>> ListOutboxAsync(CancellationToken ct = default) =>
        await _db.EmailOutbox
            .OrderByDescending(o => o.QueuedAt)
            .ThenByDescending(o => o.Id)
            .Take(200)
            .ToListAsync(ct);

    public Task<EmailOutbox?> GetOutboxByIdAsync(long id, CancellationToken ct = default) =>
        _db.EmailOutbox.FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<bool> HasGoogleConnectionAsync(CancellationToken ct = default) =>
        _db.GoogleConnections.AnyAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
