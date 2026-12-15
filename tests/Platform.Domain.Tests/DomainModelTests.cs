using FluentAssertions;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Tests;

public sealed class DomainModelTests
{
    [Fact]
    [Trait("Requirement", "FR-SET-07")]
    public void Should_DefaultJobIdPadWidthToFour_When_TenantCreated()
    {
        // Arrange & Act
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion Technologies" };

        // Assert
        tenant.Id.Should().Be(1);
        tenant.Slug.Should().Be("pravion");
        tenant.Name.Should().Be("Pravion Technologies");
        tenant.JobIdPadWidth.Should().Be(4);
        tenant.IsActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Requirement", "FR-API-09")]
    public void Should_StoreCodeStatusAndFields_When_DomainExceptionCreated()
    {
        // Arrange
        var fields = new Dictionary<string, string[]>
        {
            ["email"] = ["Email is required."]
        };

        // Act
        var ex = new DomainException("VALIDATION_ERROR", "Validation failed.", 400, fields);

        // Assert
        ex.Code.Should().Be("VALIDATION_ERROR");
        ex.HttpStatus.Should().Be(400);
        ex.Fields.Should().ContainKey("email");
    }

    [Fact]
    [Trait("Requirement", "FR-AUTH-02")]
    public void Should_ImplementTenantOwnedAndPreserveProperties_When_TenantEntitiesConstructed()
    {
        // Arrange & Act
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        var setting = new TenantSetting
        {
            TenantId = 2,
            CompanyName = "Acme",
            Address = "123 Street",
            ContactEmail = "contact@acme.example",
            HrName = "Alex",
            HrEmail = "hr@acme.example",
            LogoFileId = 7,
            CareerSiteBaseUrl = "https://acme.example"
        };
        var origin = new TenantOrigin { TenantId = 2, Origin = "https://acme.example" };
        var user = new User
        {
            TenantId = 2,
            Email = "hr@acme.example",
            PasswordHash = "hash",
            FullName = "Alex",
            IsActive = true,
            LastLoginAt = now
        };
        var counter = new Counter { TenantId = 2, CounterKey = "JOB", Value = 5 };
        var audit = new AuditLog
        {
            TenantId = 2,
            Actor = "10",
            Action = "AUTH_LOGIN",
            EntityType = "User",
            EntityId = "10",
            DetailsJson = "{}",
            Ip = "127.0.0.1",
            CreatedAt = now
        };

        // Assert
        ITenantOwned[] owned = [setting, origin, user, counter, audit];
        owned.Should().OnlyContain(o => o.TenantId == 2);
        setting.LogoFileId.Should().Be(7);
        setting.Address.Should().Be("123 Street");
        setting.ContactEmail.Should().Be("contact@acme.example");
        setting.HrName.Should().Be("Alex");
        setting.HrEmail.Should().Be("hr@acme.example");
        setting.CareerSiteBaseUrl.Should().Be("https://acme.example");
        origin.Origin.Should().Be("https://acme.example");
        user.FullName.Should().Be("Alex");
        user.LastLoginAt.Should().Be(now);
        counter.CounterKey.Should().Be("JOB");
        counter.Value.Should().Be(5);
        audit.Action.Should().Be("AUTH_LOGIN");
        audit.DetailsJson.Should().Be("{}");
        audit.Ip.Should().Be("127.0.0.1");
        audit.CreatedAt.Should().Be(now);
    }

    [Fact]
    [Trait("Requirement", "FR-SET-01")]
    public void Should_PreserveFileRecordProperties_When_Constructed()
    {
        // Arrange & Act
        var now = new DateTime(2026, 12, 4, 11, 0, 0, DateTimeKind.Utc);
        var file = new FileRecord
        {
            Id = 5,
            TenantId = 1,
            Purpose = FilePurpose.LOGO,
            StorageKey = "tenant-1/logo/abc",
            OriginalName = "logo.png",
            MimeType = "image/png",
            SizeBytes = 1024,
            Sha256 = "deadbeef",
            CreatedAt = now
        };

        // Assert
        file.Purpose.Should().Be(FilePurpose.LOGO);
        file.StorageKey.Should().Be("tenant-1/logo/abc");
        file.OriginalName.Should().Be("logo.png");
        file.MimeType.Should().Be("image/png");
        file.SizeBytes.Should().Be(1024);
        file.Sha256.Should().Be("deadbeef");
        file.CreatedAt.Should().Be(now);
    }
}
