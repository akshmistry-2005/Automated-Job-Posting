using Microsoft.EntityFrameworkCore;
using Platform.Application.Common.Interfaces;

namespace Platform.Infrastructure.Persistence.Repositories;

public sealed class AuthRepository : IAuthRepository
{
    private readonly PlatformDbContext _db;

    public AuthRepository(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<UserWithTenant?> FindByEmailAsync(string normalizedEmail, CancellationToken ct = default)
    {
        var user = await _db.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, ct);

        if (user is null)
        {
            return null;
        }

        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == user.TenantId, ct);

        if (tenant is null)
        {
            return null;
        }

        var companyName = await _db.TenantSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.TenantId == tenant.Id)
            .Select(s => s.CompanyName)
            .FirstOrDefaultAsync(ct) ?? tenant.Name;

        return new UserWithTenant(user, tenant, companyName);
    }

    public async Task<UserWithTenant?> FindByIdAsync(long userId, CancellationToken ct = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            return null;
        }

        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == user.TenantId, ct);

        if (tenant is null)
        {
            return null;
        }

        var companyName = await _db.TenantSettings
            .AsNoTracking()
            .Where(s => s.TenantId == tenant.Id)
            .Select(s => s.CompanyName)
            .FirstOrDefaultAsync(ct) ?? tenant.Name;

        return new UserWithTenant(user, tenant, companyName);
    }

    public async Task UpdatePasswordHashAsync(long userId, string newHash, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is not null)
        {
            user.PasswordHash = newHash;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task UpdateLastLoginAsync(long userId, DateTime utcNow, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is not null)
        {
            user.LastLoginAt = utcNow;
            await _db.SaveChangesAsync(ct);
        }
    }
}
