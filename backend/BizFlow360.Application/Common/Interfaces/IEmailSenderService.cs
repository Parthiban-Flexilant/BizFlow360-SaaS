namespace BizFlow360.Application.Common.Interfaces;

public sealed record SmtpAttachment(string FileName, string ContentType, byte[] Content);

public sealed record SmtpSendRequest(
    string Host,
    int Port,
    bool UseSsl,
    string? Username,
    string? Password,
    string SenderEmail,
    string? SenderName,
    string ToEmail,
    string Subject,
    string BodyText,
    SmtpAttachment? Attachment = null);

public interface IEmailSenderService
{
    Task SendAsync(SmtpSendRequest request, CancellationToken ct = default);
}

public interface ISecretProtector
{
    string Protect(string plaintext);
    string Unprotect(string protectedText);
}