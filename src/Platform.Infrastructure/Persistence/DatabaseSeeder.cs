using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Entities;

namespace Platform.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task MigrateAndSeedAsync(
        IServiceProvider services,
        bool resetSeedPassword = false,
        CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        await db.Database.MigrateAsync(ct);

        var slug = config["Seed:TenantSlug"]?.Trim().ToLowerInvariant();
        var hrEmail = config["Seed:HrEmail"]?.Trim().ToLowerInvariant();
        var hrPassword = config["Seed:HrPassword"];

        if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(hrEmail) || string.IsNullOrWhiteSpace(hrPassword))
        {
            return;
        }

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == slug, ct);
        if (tenant is null)
        {
            tenant = new Tenant
            {
                Slug = slug,
                Name = slug.Equals("pravion", StringComparison.Ordinal) ? "Pravion Technologies" : slug,
                IsActive = true,
                JobIdPadWidth = 4
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(ct);
        }

        var hasSettings = await db.TenantSettings.IgnoreQueryFilters().AnyAsync(s => s.TenantId == tenant.Id, ct);
        if (!hasSettings)
        {
            db.TenantSettings.Add(new TenantSetting
            {
                TenantId = tenant.Id,
                CompanyName = tenant.Name,
                Address = "",
                ContactEmail = hrEmail,
                HrName = "HR Admin",
                HrEmail = hrEmail,
                CareerSiteBaseUrl = "http://localhost:4000"
            });
        }

        foreach (var defaultOrigin in new[] { "http://localhost:4000", "http://localhost:4200", "https://pravion-web.akshmistry00.workers.dev" })
        {
            var hasOrigin = await db.TenantOrigins.IgnoreQueryFilters()
                .AnyAsync(o => o.TenantId == tenant.Id && o.Origin == defaultOrigin, ct);
            if (!hasOrigin)
            {
                db.TenantOrigins.Add(new TenantOrigin
                {
                    TenantId = tenant.Id,
                    Origin = defaultOrigin
                });
            }
        }

        var existingUser = await db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.Email == hrEmail, ct);
        if (existingUser is null)
        {
            var hasAnyUser = await db.Users.IgnoreQueryFilters().AnyAsync(u => u.TenantId == tenant.Id, ct);
            if (!hasAnyUser)
            {
                db.Users.Add(new User
                {
                    TenantId = tenant.Id,
                    Email = hrEmail,
                    FullName = "HR Admin",
                    PasswordHash = hasher.HashPassword(hrPassword),
                    IsActive = true
                });
            }
        }
        else if (resetSeedPassword)
        {
            existingUser.PasswordHash = hasher.HashPassword(hrPassword);
            existingUser.IsActive = true;
        }

        await db.SaveChangesAsync(ct);
    }
}
