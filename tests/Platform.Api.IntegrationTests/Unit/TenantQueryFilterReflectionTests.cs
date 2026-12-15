using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Platform.Domain.Common;
using Platform.Infrastructure.Persistence;

namespace Platform.Api.IntegrationTests.Unit;

public sealed class TenantQueryFilterReflectionTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-TEN-03")]
    [Trait("Requirement", "FR-AUTH-02")]
    public void Should_ConfigureGlobalQueryFilterOnEveryTenantOwnedEntity_When_ModelBuilt()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseMySql(
                "Server=127.0.0.1;Port=3308;Database=job_platform;Uid=platform_user;Pwd=platform_dev_password;",
                new MySqlServerVersion(new Version(8, 0, 36)))
            .Options;

        using var dbContext = new PlatformDbContext(options);

        // Act
        var tenantOwnedEntityTypes = dbContext.Model.GetEntityTypes()
            .Where(et => typeof(ITenantOwned).IsAssignableFrom(et.ClrType))
            .ToList();

        // Assert
        tenantOwnedEntityTypes.Should().NotBeEmpty();
        foreach (var entityType in tenantOwnedEntityTypes)
        {
            entityType.GetQueryFilter().Should().NotBeNull(
                $"entity {entityType.ClrType.Name} implements ITenantOwned and must have a global tenant query filter");
        }
    }
}
