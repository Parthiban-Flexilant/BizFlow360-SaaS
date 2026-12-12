using System.Net;
using System.Net.Mail;
using BizFlow360.Application.Common.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace BizFlow360.Infrastructure.Services;

public sealed class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtector _protector;
    public DataProtectionSecretProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("BizFlow360.OrganizationSecrets.v1");
    }

    public string Protect(string plaintext) => _protector.Protect(plaintext);
    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}

public sealed class SmtpEmailSenderService : IEmailSenderService
{
    public async Task SendAsync(SmtpSendRequest request, CancellationToken ct = default)
    {
        using var message = new MailMessage();
        message.From = string.IsNullOrWhiteSpace(request.SenderName)
            ? new MailAddress(request.SenderEmail)
            : new MailAddress(request.SenderEmail, request.SenderName);
        message.To.Add(new MailAddress(request.ToEmail));
        message.Subject = request.Subject;
        message.Body = request.BodyText;
        message.IsBodyHtml = false;

        MemoryStream? attachmentStream = null;
        try
        {
            if (request.Attachment is not null)
            {
                attachmentStream = new MemoryStream(request.Attachment.Content);
                message.Attachments.Add(new Attachment(attachmentStream, request.Attachment.FileName, request.Attachment.ContentType));
            }

            using var client = new SmtpClient(request.Host, request.Port)
            {
                EnableSsl = request.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 15000
            };

            if (!string.IsNullOrWhiteSpace(request.Username))
            {
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(request.Username, request.Password ?? string.Empty);
            }

            await client.SendMailAsync(message, ct);
        }
        finally
        {
            attachmentStream?.Dispose();
        }
    }
}