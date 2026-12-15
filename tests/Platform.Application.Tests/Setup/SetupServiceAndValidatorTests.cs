using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Setup;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Setup;

public sealed class SetupServiceAndValidatorTests
{
    private readonly ISetupRepository _repo = Substitute.For<ISetupRepository>();
    private readonly IFileStore _fileStore = Substitute.For<IFileStore>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    private SetupService CreateSut() => new(_repo, _fileStore, _tenantContext, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "FR-SET-07")]
    public void Should_ValidateCompanyProfileAndJobIdWidth_When_InvalidInputsProvided()
    {
        // Arrange
        var validator = new UpdateCompanyProfileRequestValidator();
        var invalid = new UpdateCompanyProfileRequest("", "", "not-an-email", "", "bad", "not-a-url", 1);

        // Act
        var result = validator.Validate(invalid);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.CompanyName));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.ContactEmail));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.HrName));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.HrEmail));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.CareerSiteBaseUrl));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateCompanyProfileRequest.JobIdPadWidth));
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-05")]
    public void Should_RejectInvalidOriginsAndTrailingPaths_When_ValidatingOrigins()
    {
        // Arrange
        var validator = new UpdateOriginsRequestValidator();
        var invalid = new UpdateOriginsRequest(["http://localhost:4000/", "ftp://bad.example", "not-a-url"]);

        // Act
        var result = validator.Validate(invalid);

        // Assert
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "NFR-SEC-04")]
    public void Should_ValidatePngJpegAndPdfMagicBytes_When_CheckingFileSignatures()
    {
        // Arrange
        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        byte[] validJpeg = [0xFF, 0xD8, 0xFF, 0xE0];
        byte[] exeBytes = [0x4D, 0x5A, 0x90, 0x00];

        // Act & Assert
        FileSignatureChecker.IsValidSignature(FilePurpose.LOGO, "logo.png", "image/png", validPng).Should().BeTrue();
        FileSignatureChecker.IsValidSignature(FilePurpose.LOGO, "logo.jpg", "image/jpeg", validJpeg).Should().BeTrue();
        FileSignatureChecker.IsValidSignature(FilePurpose.LOGO, "fake.png", "image/png", exeBytes).Should().BeFalse();
        FileSignatureChecker.IsValidSignature(FilePurpose.LOGO, "logo.svg", "image/svg+xml", validPng).Should().BeFalse();
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "FR-SET-07")]
    public async Task Should_UpdateProfileAndJobIdWidth_When_CompanyProfileSaved()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 4 };
        var setting = new TenantSetting { TenantId = 1, CompanyName = "Old Name" };
        _tenantContext.TenantId.Returns(1L);
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>()).Returns(tenant);
        _repo.GetCurrentSettingsAsync(Arg.Any<CancellationToken>()).Returns(setting);

        var sut = CreateSut();
        var request = new UpdateCompanyProfileRequest(
            "Pravion Technologies",
            "Level 6, Orion Business Towers",
            "careers@pravion.example",
            "Neha Kulkarni",
            "hr@pravion.example",
            "http://localhost:4000",
            5);

        // Act
        var result = await sut.UpdateCompanyProfileAsync(request, "1", "127.0.0.1");

        // Assert
        result.CompanyName.Should().Be("Pravion Technologies");
        result.JobIdPadWidth.Should().Be(5);
        tenant.JobIdPadWidth.Should().Be(5);
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "NFR-SEC-04")]
    public async Task Should_RejectOversizedOrSpoofedLogo_When_UploadingLogo()
    {
        // Arrange
        _tenantContext.TenantId.Returns(1L);
        var sut = CreateSut();
        await using var oversized = new MemoryStream(new byte[(1024 * 1024) + 1]);
        await using var spoofed = new MemoryStream([0x4D, 0x5A, 0x90, 0x00, 0x00, 0x00, 0x00, 0x00]);

        // Act
        var actSize = () => sut.UploadLogoAsync("logo.png", "image/png", oversized, "1", "127.0.0.1");
        var actType = () => sut.UploadLogoAsync("fake.png", "image/png", spoofed, "1", "127.0.0.1");

        // Assert
        var exSize = await actSize.Should().ThrowAsync<DomainException>();
        exSize.Which.HttpStatus.Should().Be(413);

        var exType = await actType.Should().ThrowAsync<DomainException>();
        exType.Which.HttpStatus.Should().Be(415);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-05")]
    public async Task Should_NormalizeAndDeduplicateOrigins_When_UpdatingOrigins()
    {
        // Arrange
        _tenantContext.TenantId.Returns(1L);
        var sut = CreateSut();
        var request = new UpdateOriginsRequest(["HTTP://Localhost:4000", "http://localhost:4000", "https://careers.pravion.com"]);

        // Act
        var result = await sut.UpdateOriginsAsync(request, "1", "127.0.0.1");

        // Assert
        result.Origins.Should().BeEquivalentTo(["http://localhost:4000", "https://careers.pravion.com"]);
        await _repo.Received(1).ReplaceOriginsAsync(
            Arg.Is<IReadOnlyList<string>>(l => l.Count == 2),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "FR-SET-05")]
    public async Task Should_ReturnProfileAndOrigins_When_ReadingSettings()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 4 };
        var setting = new TenantSetting
        {
            TenantId = 1,
            CompanyName = "Pravion",
            Address = "Addr",
            ContactEmail = "c@p.com",
            HrName = "Neha",
            HrEmail = "hr@p.com",
            CareerSiteBaseUrl = "http://localhost:4000",
            LogoFileId = 9
        };
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>()).Returns(tenant);
        _repo.GetCurrentSettingsAsync(Arg.Any<CancellationToken>()).Returns(setting);
        _repo.GetCurrentOriginsAsync(Arg.Any<CancellationToken>()).Returns(["http://localhost:4000"]);

        var sut = CreateSut();

        // Act
        var profile = await sut.GetCompanyProfileAsync();
        var origins = await sut.GetOriginsAsync();

        // Assert
        profile.HasLogo.Should().BeTrue();
        profile.LogoUrl.Should().Be("/api/v1/admin/settings/logo");
        origins.Origins.Should().ContainSingle("http://localhost:4000");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-SET-01")]
    [Trait("Requirement", "NFR-SEC-04")]
    public async Task Should_ReplaceOldLogoAndServeLogoStream_When_LogoUploadedAndRead()
    {
        // Arrange
        var tenant = new Tenant { Id = 1, Slug = "pravion", Name = "Pravion", JobIdPadWidth = 4 };
        var oldLogo = new FileRecord { Id = 3, TenantId = 1, StorageKey = "tenant-1/logo/old", MimeType = "image/png", OriginalName = "old.png" };
        var setting = new TenantSetting { TenantId = 1, CompanyName = "Pravion", LogoFileId = 3 };
        _tenantContext.TenantId.Returns(1L);
        _repo.GetCurrentTenantAsync(Arg.Any<CancellationToken>()).Returns(tenant);
        _repo.GetCurrentSettingsAsync(Arg.Any<CancellationToken>()).Returns(setting);
        _repo.GetLogoFileAsync(3, Arg.Any<CancellationToken>()).Returns(oldLogo);

        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];
        _fileStore.SaveAsync(1L, FilePurpose.LOGO, Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileResult("tenant-1/logo/new", validPng.Length, "abc"));
        _fileStore.OpenReadAsync("tenant-1/logo/old", Arg.Any<CancellationToken>())
            .Returns(new MemoryStream(validPng));

        var sut = CreateSut();

        // Act: read old logo first
        var fetched = await sut.GetLogoAsync();
        fetched.Should().NotBeNull();
        fetched!.MimeType.Should().Be("image/png");

        // Act: upload replacement logo
        await using var uploadStream = new MemoryStream(validPng);
        var updated = await sut.UploadLogoAsync("logo.png", "image/png", uploadStream, "1", "127.0.0.1");

        // Assert
        updated.HasLogo.Should().BeTrue();
        await _fileStore.Received(1).DeleteAsync("tenant-1/logo/old", Arg.Any<CancellationToken>());
        await _repo.Received(1).RemoveFileRecordAsync(oldLogo, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "NFR-SEC-04")]
    public void Should_CheckPdfAndOnboardingSignatures_When_ValidatingOtherFilePurposes()
    {
        // Arrange
        byte[] pdfMagic = "%PDF-1.7"u8.ToArray();
        byte[] pngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        // Act & Assert
        FileSignatureChecker.IsValidSignature(FilePurpose.RESUME, "cv.pdf", "application/pdf", pdfMagic).Should().BeTrue();
        FileSignatureChecker.IsValidSignature(FilePurpose.COVER_LETTER, "cl.pdf", "application/pdf", pngMagic).Should().BeFalse();
        FileSignatureChecker.IsValidSignature(FilePurpose.ONBOARDING_DOC, "doc.pdf", "application/pdf", pdfMagic).Should().BeTrue();
        FileSignatureChecker.IsValidSignature(FilePurpose.ONBOARDING_DOC, "id.png", "image/png", pngMagic).Should().BeTrue();
    }
}
