using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.Public;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Public;

public sealed class PublicApplyServiceTests
{
    private readonly IPublicJobsRepository _jobsRepo = Substitute.For<IPublicJobsRepository>();
    private readonly IApplicationRepository _appRepo = Substitute.For<IApplicationRepository>();
    private readonly IFileStore _fileStore = Substitute.For<IFileStore>();
    private readonly ICounterService _counter = Substitute.For<ICounterService>();
    private readonly IApplyRateLimiter _rateLimiter = Substitute.For<IApplyRateLimiter>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public PublicApplyServiceTests()
    {
        _clock.UtcNow.Returns(new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc));
        _tenantContext.TenantId.Returns(1L);
        _rateLimiter.TryConsume(Arg.Any<string>()).Returns(true);
    }

    private PublicApplyService CreateSut() =>
        new(_jobsRepo, _appRepo, _fileStore, _counter, _rateLimiter, _tenantContext, _clock);

    private static Job OpenJob() => new()
    {
        Id = 7,
        TenantId = 1,
        JobCode = "JOB0007",
        Title = "Senior .NET Developer",
        PlatformsJson = "[\"CAREER_PAGE\"]",
        Status = JobStatus.OPEN
    };

    private static PublicApplyFileInput ValidPdf(string name = "resume.pdf") =>
        new(name, "application/pdf", new MemoryStream("%PDF-1.7\nhello"u8.ToArray()));

    private static PublicApplyCommand ValidCommand(
        string? email = "Riya@Example.com",
        decimal? exp = 4m,
        string? consent = "true",
        string? honeypot = null,
        string? utmSource = "linkedin",
        PublicApplyFileInput? resume = null,
        PublicApplyFileInput? coverLetter = null) =>
        new(
            "JOB0007",
            "Riya Patel",
            email,
            exp,
            ".NET, MySQL",
            consent,
            utmSource,
            "job_listing",
            "JOB0007",
            honeypot,
            resume ?? ValidPdf("resume.pdf"),
            coverLetter ?? ValidPdf("cover.pdf"),
            "203.0.113.5");

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-06")]
    [Trait("TestId", "TC-API-12")]
    [Trait("Requirement", "FR-API-06")]
    [Trait("Requirement", "FR-APP-04")]
    public async Task Should_SaveFilesHistoryAndReturnReference_When_ApplyIsValid()
    {
        // Arrange
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(OpenJob());
        _appRepo.ExistsForJobAndEmailAsync(7, "riya@example.com", Arg.Any<CancellationToken>()).Returns(false);
        _counter.NextAsync(1L, "APP-2026", Arg.Any<CancellationToken>()).Returns(1L);
        _fileStore.SaveAsync(1L, Arg.Any<FilePurpose>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileResult("tenant-1/resume/abc", 12, "deadbeef"));

        var sut = CreateSut();

        // Act
        var result = await sut.ApplyAsync(ValidCommand());

        // Assert
        result.ApplicationReference.Should().Be("APP-2026-0001");
        await _appRepo.Received(2).AddFileAsync(Arg.Any<FileRecord>(), Arg.Any<CancellationToken>());
        await _appRepo.Received(1).AddApplicationAsync(
            Arg.Is<Domain.Entities.Application>(a =>
                a.ApplicationCode == "APP-2026-0001" &&
                a.EmailNormalized == "riya@example.com" &&
                a.TotalExperienceYears == 4m &&
                a.SourceLabel == "LinkedIn" &&
                a.UtmSource == "linkedin" &&
                a.Status == ApplicationStatus.Applied),
            Arg.Any<CancellationToken>());
        await _appRepo.Received(1).AddStatusHistoryAsync(
            Arg.Is<ApplicationStatusHistory>(h => h.ToStatus == ApplicationStatus.Applied),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-07")]
    [Trait("TestId", "TC-API-08")]
    [Trait("Requirement", "FR-API-07")]
    public async Task Should_Return409_When_DuplicateEmailOrJobClosed()
    {
        // Arrange
        var closedJob = OpenJob();
        closedJob.Status = JobStatus.CLOSED;
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(closedJob);

        var sut = CreateSut();
        var closedEx = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand()));
        closedEx.HttpStatus.Should().Be(409);
        closedEx.Code.Should().Be("JOB_CLOSED");

        // Duplicate email check
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(OpenJob());
        _appRepo.ExistsForJobAndEmailAsync(7, "riya@example.com", Arg.Any<CancellationToken>()).Returns(true);

        var dupEx = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(email: "RIYA@EXAMPLE.COM")));
        dupEx.HttpStatus.Should().Be(409);
        dupEx.Code.Should().Be("DUPLICATE_APPLICATION");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-09")]
    [Trait("Requirement", "FR-API-07")]
    [Trait("Requirement", "NFR-SEC-04")]
    public async Task Should_RejectExeRenamedPdfOversizedAndEmptyFile_When_ValidatingUploads()
    {
        // Arrange
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(OpenJob());
        var sut = CreateSut();

        var exePdf = new PublicApplyFileInput("bad.pdf", "application/pdf", new MemoryStream([0x4D, 0x5A, 0x90, 0x00, 0x01]));
        var bigPdf = new PublicApplyFileInput("big.pdf", "application/pdf", new MemoryStream(new byte[(5 * 1024 * 1024) + 1]));
        var emptyPdf = new PublicApplyFileInput("empty.pdf", "application/pdf", new MemoryStream([]));

        // Act & Assert
        var ex1 = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(resume: exePdf)));
        ex1.HttpStatus.Should().Be(415);
        ex1.Code.Should().Be("UNSUPPORTED_FILE_TYPE");

        var ex2 = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(resume: bigPdf)));
        ex2.HttpStatus.Should().Be(413);
        ex2.Code.Should().Be("FILE_TOO_LARGE");

        var ex3 = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(resume: emptyPdf)));
        ex3.HttpStatus.Should().Be(400);
        ex3.Code.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-API-10")]
    [Trait("TestId", "TC-API-11")]
    [Trait("TestId", "TC-API-13")]
    [Trait("Requirement", "FR-API-07")]
    [Trait("Requirement", "FR-API-08")]
    [Trait("Requirement", "FR-API-10")]
    public async Task Should_RejectFilledHoneypotMissingFieldsAndRateLimit_When_AbuseOrInvalidInput()
    {
        // Arrange
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(OpenJob());
        var sut = CreateSut();

        // Honeypot filled
        var exHoneypot = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(honeypot: "https://spam.bot")));
        exHoneypot.HttpStatus.Should().Be(400);

        // Missing consent and experience
        var exFields = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand(exp: null, consent: "false")));
        exFields.HttpStatus.Should().Be(400);
        exFields.Fields.Should().ContainKey("totalExperienceYears");
        exFields.Fields.Should().ContainKey("consentAccepted");

        // Rate limited
        _rateLimiter.TryConsume("203.0.113.5").Returns(false);
        var exRate = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(ValidCommand()));
        exRate.HttpStatus.Should().Be(429);
        exRate.Code.Should().Be("RATE_LIMITED");
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-APP-08")]
    [Trait("Requirement", "FR-APP-10")]
    public async Task Should_EnqueueApplicantConfirmation_When_EmailServiceConfigured()
    {
        var emailService = Substitute.For<Platform.Application.Features.Emails.IEmailService>();
        _jobsRepo.FindNonDraftByCodeAsync("JOB0007", Arg.Any<CancellationToken>()).Returns(OpenJob());
        _appRepo.ExistsForJobAndEmailAsync(7, "riya@example.com", Arg.Any<CancellationToken>()).Returns(false);
        _fileStore.SaveAsync(1, Arg.Any<FilePurpose>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileResult("1/test.pdf", 12, new string('a', 64)));
        _counter.NextAsync(1, "APP-2026", Arg.Any<CancellationToken>()).Returns(5L);

        var sut = new PublicApplyService(_jobsRepo, _appRepo, _fileStore, _counter, _rateLimiter, _tenantContext, _clock, emailService);
        await sut.ApplyAsync(ValidCommand());

        await emailService.Received(1).EnqueueApplicantConfirmationAsync(
            Arg.Is<Domain.Entities.Application>(a => a.ApplicationCode == "APP-2026-0005"),
            Arg.Is<Job>(j => j.JobCode == "JOB0007"),
            Arg.Any<CancellationToken>());
    }
}
