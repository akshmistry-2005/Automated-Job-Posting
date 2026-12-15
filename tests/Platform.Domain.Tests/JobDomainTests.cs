using FluentAssertions;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Tests;

public sealed class JobDomainTests
{
    [Fact]
    [Trait("TestId", "TC-JOB-01")]
    [Trait("Requirement", "FR-JOB-01")]
    public void Should_FormatJobCodeWithZeroPadding_When_SequenceProvided()
    {
        Job.FormatJobCode(1, 4).Should().Be("JOB0001");
        Job.FormatJobCode(2, 4).Should().Be("JOB0002");
        Job.FormatJobCode(12, 4).Should().Be("JOB0012");
    }

    [Fact]
    [Trait("TestId", "TC-JOB-03")]
    [Trait("Requirement", "FR-SET-07")]
    public void Should_FormatJobCodeWithWidthFive_When_PadWidthIsFive()
    {
        Job.FormatJobCode(1, 5).Should().Be("JOB00001");
    }

    [Fact]
    [Trait("Requirement", "FR-JOB-05")]
    [Trait("Requirement", "FR-JOB-08")]
    public void Should_TransitionDraftToOpenToClosedAndRejectInvalidMoves_When_StateMethodsCalled()
    {
        // Arrange
        var now = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        var job = new Job { JobCode = "JOB0001", Status = JobStatus.DRAFT };

        // Cannot close a DRAFT
        var closeDraft = () => job.Close(now);
        closeDraft.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(409);

        // Confirm DRAFT -> OPEN
        job.Confirm(now);
        job.Status.Should().Be(JobStatus.OPEN);
        job.ConfirmedAt.Should().Be(now);

        // Close OPEN -> CLOSED
        var closedAt = now.AddHours(2);
        job.Close(closedAt);
        job.Status.Should().Be(JobStatus.CLOSED);
        job.ClosedAt.Should().Be(closedAt);

        // Cannot confirm or reopen CLOSED
        var reopen = () => job.Confirm(closedAt);
        reopen.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(409);
    }
}
