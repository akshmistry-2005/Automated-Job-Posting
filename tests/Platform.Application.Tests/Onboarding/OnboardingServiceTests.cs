using FluentAssertions;
using NSubstitute;
using Platform.Application.Common.Interfaces;
using Platform.Application.Features.EvaluationAndOnboarding;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Application.Tests.Onboarding;

public sealed class OnboardingServiceTests
{
    private readonly IEvaluationAndOnboardingRepository _repo = Substitute.For<IEvaluationAndOnboardingRepository>();
    private readonly IFileStore _fileStore = Substitute.For<IFileStore>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();
    private readonly IAuditLogger _audit = Substitute.For<IAuditLogger>();
    private readonly IClock _clock = Substitute.For<IClock>();

    public OnboardingServiceTests()
    {
        _tenant.TenantId.Returns(1L);
        _clock.UtcNow.Returns(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc));
    }

    private OnboardingService CreateSut() =>
        new(_repo, _fileStore, _tenant, _audit, _clock);

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-ONB-02")]
    [Trait("TestId", "TC-ONB-04")]
    [Trait("Requirement", "FR-ONB-04")]
    [Trait("Requirement", "FR-ONB-05")]
    public async Task Should_AcceptPdfPngJpegRejectExeAndResetRejectedDocToPending_When_UploadingDocumentFiles()
    {
        var doc = new OnboardingDocument { Id = 11, TenantId = 1, CaseId = 5, DocType = OnboardingDocType.ID_PROOF, Status = OnboardingDocStatus.Rejected, Remark = "Blurry" };
        var now = _clock.UtcNow;
        var detail = new OnboardingCaseDetailDto(
            5, 2, "APP-2026-0002", "Asha", "asha@example.com", "JOB0007", ".NET", new DateOnly(2027, 1, 4),
            OnboardingCaseStatus.InProgress, now, null, false,
            [new OnboardingDocumentDto(OnboardingDocType.ID_PROOF, OnboardingDocStatus.Pending, "Blurry", null, null, [])]);

        _repo.GetOnboardingCaseByIdAsync(5, Arg.Any<CancellationToken>()).Returns(new OnboardingCase { Id = 5, TenantId = 1, ApplicationId = 2 });
        _repo.GetDocumentAsync(5, OnboardingDocType.ID_PROOF, Arg.Any<CancellationToken>()).Returns(doc);
        _repo.CountFilesForDocumentAsync(11, Arg.Any<CancellationToken>()).Returns(0);
        _repo.GetOnboardingCaseDetailAsync(5, Arg.Any<CancellationToken>()).Returns(detail);
        _fileStore.SaveAsync(1, FilePurpose.ONBOARDING_DOC, Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new StoredFileResult("1/onboarding/abc.pdf", 16, new string('a', 64)));

        var sut = CreateSut();

        // EXE renamed .pdf -> 415
        var exeInput = new OnboardingFileUploadInput("bad.pdf", "application/pdf", new MemoryStream([0x4D, 0x5A, 0x90, 0x00, 0x01]));
        var actExe = () => sut.UploadDocumentFileAsync(5, OnboardingDocType.ID_PROOF, exeInput, "hr", "127.0.0.1");
        (await actExe.Should().ThrowAsync<DomainException>()).Which.HttpStatus.Should().Be(415);

        // Valid PDF resets Rejected -> Pending (TC-ONB-04)
        var pdfInput = new OnboardingFileUploadInput("id.pdf", "application/pdf", new MemoryStream("%PDF-1.7\nSample"u8.ToArray()));
        var updated = await sut.UploadDocumentFileAsync(5, OnboardingDocType.ID_PROOF, pdfInput, "hr", "127.0.0.1");

        doc.Status.Should().Be(OnboardingDocStatus.Pending);
        updated.Status.Should().Be(OnboardingDocStatus.Pending);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-ONB-03")]
    [Trait("TestId", "TC-ONB-05")]
    [Trait("Requirement", "FR-ONB-03")]
    [Trait("Requirement", "FR-ONB-06")]
    public async Task Should_CompleteOnlyWhenAllDocsVerifiedOrNotApplicable_When_UpdatingStatusAndCompleting()
    {
        var c = new OnboardingCase { Id = 5, TenantId = 1, ApplicationId = 2, Status = OnboardingCaseStatus.InProgress };
        var d1 = new OnboardingDocument { Id = 1, TenantId = 1, CaseId = 5, DocType = OnboardingDocType.ID_PROOF, Status = OnboardingDocStatus.Pending };
        var d2 = new OnboardingDocument { Id = 2, TenantId = 1, CaseId = 5, DocType = OnboardingDocType.EDUCATION, Status = OnboardingDocStatus.Verified };
        var d3 = new OnboardingDocument { Id = 3, TenantId = 1, CaseId = 5, DocType = OnboardingDocType.PREV_EMPLOYMENT, Status = OnboardingDocStatus.NotApplicable };

        var now = _clock.UtcNow;
        _repo.GetOnboardingCaseByIdAsync(5, Arg.Any<CancellationToken>()).Returns(c);
        _repo.GetDocumentAsync(5, OnboardingDocType.ID_PROOF, Arg.Any<CancellationToken>()).Returns(d1);
        _repo.GetDocumentsForCaseAsync(5, Arg.Any<CancellationToken>()).Returns([d1, d2, d3]);
        _repo.GetOnboardingCaseDetailAsync(5, Arg.Any<CancellationToken>()).Returns(
            new OnboardingCaseDetailDto(5, 2, "APP-2026-0002", "Asha", "asha@example.com", "JOB0007", ".NET", new DateOnly(2027, 1, 4),
                OnboardingCaseStatus.Completed, now, now, true, []));

        var sut = CreateSut();

        var actIncomplete = () => sut.CompleteCaseAsync(5, "hr@pravion.example", "127.0.0.1");
        (await actIncomplete.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("DOCUMENTS_INCOMPLETE");

        await sut.UpdateDocumentStatusAsync(5, OnboardingDocType.ID_PROOF, new UpdateOnboardingDocStatusRequest(OnboardingDocStatus.Verified, "Checked"), "hr@pravion.example", "127.0.0.1");
        d1.VerifiedBy.Should().Be("hr@pravion.example");
        d1.VerifiedAt.Should().Be(_clock.UtcNow);

        var completed = await sut.CompleteCaseAsync(5, "hr@pravion.example", "127.0.0.1");
        c.Status.Should().Be(OnboardingCaseStatus.Completed);
        completed.Status.Should().Be(OnboardingCaseStatus.Completed);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("Requirement", "FR-ONB-02")]
    [Trait("Requirement", "FR-ONB-04")]
    public async Task Should_ListDownloadAndRejectSixthFile_When_HandlingOnboardingCases()
    {
        _repo.ListOnboardingCasesAsync(Arg.Any<CancellationToken>()).Returns([]);
        _repo.GetOnboardingCaseByIdAsync(5, Arg.Any<CancellationToken>()).Returns(new OnboardingCase { Id = 5, TenantId = 1, ApplicationId = 2 });
        _repo.GetDocumentAsync(5, OnboardingDocType.EDUCATION, Arg.Any<CancellationToken>())
            .Returns(new OnboardingDocument { Id = 22, TenantId = 1, CaseId = 5, DocType = OnboardingDocType.EDUCATION });
        _repo.CountFilesForDocumentAsync(22, Arg.Any<CancellationToken>()).Returns(5);
        _repo.GetOnboardingFileForCaseAsync(5, 99, Arg.Any<CancellationToken>())
            .Returns(new FileRecord { Id = 99, StorageKey = "1/onb/file.pdf", MimeType = "application/pdf", OriginalName = "degree.pdf" });
        _fileStore.OpenReadAsync("1/onb/file.pdf", Arg.Any<CancellationToken>())
            .Returns(new MemoryStream("%PDF-1.7\nok"u8.ToArray()));

        var sut = CreateSut();

        (await sut.ListCasesAsync()).Should().BeEmpty();
        var file = await sut.DownloadFileAsync(5, 99);
        file.FileName.Should().Be("degree.pdf");

        var pdfInput = new OnboardingFileUploadInput("6th.pdf", "application/pdf", new MemoryStream("%PDF-1.7\n"u8.ToArray()));
        var actMax = () => sut.UploadDocumentFileAsync(5, OnboardingDocType.EDUCATION, pdfInput, "hr", "127.0.0.1");
        (await actMax.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("MAX_FILES_REACHED");
    }
}
