using FluentAssertions;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using Platform.Domain.Enums;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Tests;

public sealed class InterviewDomainTests
{
    [Fact]
    [Trait("Level", "Unit")]
    [Trait("TestId", "TC-INT-01")]
    [Trait("TestId", "TC-INT-07")]
    [Trait("Requirement", "FR-INT-01")]
    public void Should_ConvertIstSlotToUtcAndRejectPastOrInvertedTimes_When_ParsingSlot()
    {
        // 2026-12-08 04:00 UTC == 2026-12-08 09:30 IST
        var utcNow = new DateTime(2026, 12, 8, 4, 0, 0, DateTimeKind.Utc);
        var slotDate = new DateOnly(2026, 12, 12);

        // 11:00 AM IST -> 05:30 UTC; 11:45 AM IST -> 06:15 UTC
        var (startUtc, endUtc) = IstTimeHelper.ParseIstSlotToUtc(
            slotDate,
            new TimeOnly(11, 0),
            new TimeOnly(11, 45),
            utcNow);

        startUtc.Should().Be(new DateTime(2026, 12, 12, 5, 30, 0, DateTimeKind.Utc));
        endUtc.Should().Be(new DateTime(2026, 12, 12, 6, 15, 0, DateTimeKind.Utc));
        IstTimeHelper.FormatIstDate(startUtc).Should().Be("12-12-2026");
        IstTimeHelper.FormatIstTimeRange(startUtc, endUtc).Should().Be("11:00 AM to 11:45 AM IST");

        // End before start -> 400
        var actInverted = () => IstTimeHelper.ParseIstSlotToUtc(
            slotDate,
            new TimeOnly(14, 0),
            new TimeOnly(13, 0),
            utcNow);
        actInverted.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(400);

        // Past date -> 400
        var actPast = () => IstTimeHelper.ParseIstSlotToUtc(
            new DateOnly(2026, 12, 7),
            new TimeOnly(11, 0),
            new TimeOnly(11, 30),
            utcNow);
        actPast.Should().Throw<DomainException>().Which.HttpStatus.Should().Be(400);
    }

    [Fact]
    [Trait("Level", "Unit")]
    public void Should_InitializeInterviewEntitiesAndGoogleConnection_When_Constructed()
    {
        var now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);
        var conn = new GoogleConnection
        {
            Id = 1,
            TenantId = 2,
            AccountEmail = "hr@pravion.example",
            EncryptedRefreshToken = "v1:tok",
            ConnectedAt = now
        };
        var interview = new Interview
        {
            Id = 5,
            TenantId = 2,
            JobId = 7,
            Mode = InterviewMode.Online,
            StartsAtUtc = now.AddDays(1),
            EndsAtUtc = now.AddDays(1).AddMinutes(45),
            MeetingLink = "https://meet.google.com/abc-defg-hij",
            GoogleEventId = "evt_1",
            CreatedAt = now
        };
        var cand = new InterviewCandidate { Id = 8, TenantId = 2, InterviewId = 5, ApplicationId = 10, OutboxId = 99 };

        conn.AccountEmail.Should().Be("hr@pravion.example");
        interview.Mode.Should().Be(InterviewMode.Online);
        cand.OutboxId.Should().Be(99);
    }
}
