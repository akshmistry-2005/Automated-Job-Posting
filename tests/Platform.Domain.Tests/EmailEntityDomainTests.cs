using FluentAssertions;
using Platform.Domain.Entities;
using Platform.Domain.Enums;

namespace Platform.Domain.Tests;

public sealed class EmailEntityDomainTests
{
    [Fact]
    [Trait("Level", "Unit")]
    public void Should_InitializeDefaultsAndStoreEmailEntities_When_Constructed()
    {
        var now = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

        var conn = new EmailConnection
        {
            Id = 1,
            TenantId = 2,
            Host = "smtp.example.com",
            Port = 587,
            Security = SmtpSecurityMode.STARTTLS,
            Username = "hr@example.com",
            EncryptedPassword = "v1:cipher",
            FromName = "Careers",
            FromAddress = "careers@example.com",
            LastTestAt = now,
            LastTestOk = true
        };

        var tpl = new EmailTemplate
        {
            Id = 3,
            TenantId = 2,
            TemplateType = EmailTemplateType.Shortlist,
            Name = "Shortlist",
            Subject = "Shortlisted",
            BodyHtml = "<p>Hi</p>",
            UpdatedAt = now
        };

        var outbox = new EmailOutbox
        {
            Id = 4,
            TenantId = 2,
            EmailType = EmailTemplateType.ApplicantConfirmation,
            ApplicationId = 10,
            ToEmail = "riya@example.com",
            Subject = "Received",
            BodyHtml = "<p>Received</p>",
            Status = EmailOutboxStatus.Queued,
            Attempts = 0,
            LastError = null,
            QueuedAt = now,
            NextAttemptAt = now,
            SentAt = null,
            IdempotencyKey = "confirm:2:10"
        };

        conn.Host.Should().Be("smtp.example.com");
        conn.LastTestOk.Should().BeTrue();
        tpl.TemplateType.Should().Be(EmailTemplateType.Shortlist);
        outbox.Status.Should().Be(EmailOutboxStatus.Queued);
        outbox.IdempotencyKey.Should().Be("confirm:2:10");
    }
}
