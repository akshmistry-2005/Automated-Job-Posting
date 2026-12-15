using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Enums;

namespace Platform.Infrastructure.Email;

public sealed class MailKitEmailSender : IEmailSender
{
    public async Task SendAsync(
        EmailSmtpSettings settings,
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

        var socketOption = settings.Security switch
        {
            SmtpSecurityMode.NONE => SecureSocketOptions.None,
            SmtpSecurityMode.STARTTLS => SecureSocketOptions.StartTls,
            SmtpSecurityMode.SSL => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.Auto
        };

        using var client = new SmtpClient
        {
            Timeout = 15_000
        };

        await client.ConnectAsync(settings.Host, settings.Port, socketOption, ct);
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            await client.AuthenticateAsync(settings.Username, settings.Password, ct);
        }

        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
