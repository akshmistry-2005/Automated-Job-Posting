using Platform.Domain.Enums;

namespace Platform.Application.Common.Interfaces;

public interface ISecretEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
}

public sealed record EmailSmtpSettings(
    string Host,
    int Port,
    SmtpSecurityMode Security,
    string Username,
    string Password,
    string FromName,
    string FromAddress);

public interface IEmailSender
{
    Task SendAsync(
        EmailSmtpSettings settings,
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken ct = default);
}
