using FluentAssertions;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Tests;

public sealed class EvaluationAndOnboardingDomainTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-EVA-03")]
    [Trait("Requirement", "FR-EVA-03")]
    public void Should_RejectPastJoiningDate_When_ParsingOfferJoiningDate()
    {
        // 2026-12-08 04:00 UTC == 2026-12-08 09:30 IST
        var utcNow = new DateTime(2026, 12, 8, 4, 0, 0, DateTimeKind.Utc);

        IstTimeHelper.ParseFutureOrTodayIstDate("2026-12-08", utcNow).Should().Be(new DateOnly(2026, 12, 8));
        IstTimeHelper.ParseFutureOrTodayIstDate("2027-01-04", utcNow).Should().Be(new DateOnly(2027, 1, 4));

        var actPast = () => IstTimeHelper.ParseFutureOrTodayIstDate("2026-12-07", utcNow);
        actPast.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(400);
    }

    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-ONB-03")]
    [Trait("TestId", "TC-ONB-04")]
    [Trait("TestId", "TC-ONB-05")]
    [Trait("Requirement", "FR-ONB-03")]
    [Trait("Requirement", "FR-ONB-05")]
    [Trait("Requirement", "FR-ONB-06")]
    public void Should_RequireAllThreeVerifiedOrNotApplicableAndRequireRejectRemark_When_ManagingOnboarding()
    {
        var now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
        var onboardingCase = new OnboardingCase { Id = 1, TenantId = 1, ApplicationId = 10, CreatedAt = now };
        var docs = new List<OnboardingDocument>
        {
            new() { Id = 1, TenantId = 1, CaseId = 1, DocType = OnboardingDocType.ID_PROOF },
            new() { Id = 2, TenantId = 1, CaseId = 1, DocType = OnboardingDocType.EDUCATION },
            new() { Id = 3, TenantId = 1, CaseId = 1, DocType = OnboardingDocType.PREV_EMPLOYMENT }
        };

        // Reject without remark -> 400
        var actNoRemark = () => docs[0].SetStatus(OnboardingDocStatus.Rejected, " ", "hr@pravion.example", now);
        actNoRemark.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(400);

        // Reject with remark, then upload sets back to Pending (TC-ONB-04)
        docs[0].SetStatus(OnboardingDocStatus.Rejected, "Blurry photo", "hr@pravion.example", now);
        docs[0].Status.Should().Be(OnboardingDocStatus.Rejected);
        docs[0].OnFileUploaded();
        docs[0].Status.Should().Be(OnboardingDocStatus.Pending);

        // Cannot complete while any doc is Pending (TC-ONB-03)
        docs[0].SetStatus(OnboardingDocStatus.Verified, "Clear", "hr@pravion.example", now);
        docs[0].VerifiedBy.Should().Be("hr@pravion.example");
        docs[0].VerifiedAt.Should().Be(now);
        docs[1].SetStatus(OnboardingDocStatus.Verified, null, "hr@pravion.example", now);
        var actIncomplete = () => onboardingCase.Complete(docs, now);
        actIncomplete.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(409);

        // Mark 3rd doc NotApplicable -> can complete!
        docs[2].SetStatus(OnboardingDocStatus.NotApplicable, "Fresher", "hr@pravion.example", now);
        onboardingCase.Complete(docs, now);
        onboardingCase.Status.Should().Be(OnboardingCaseStatus.Completed);
        onboardingCase.CompletedAt.Should().Be(now);
    }
}
