using System.Diagnostics.CodeAnalysis;
using E_CommerceApplication.Infrastructure.EmailInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace E_CommerceApplication.Infrastructure.EmailInfrastructure.Implementation;

[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
public class EmailService(
    IOptions<EmailSettings> emailOptions,
    ILogger<EmailService> logger) : IEmailService
{
    private readonly EmailSettings _emailSettings =
        emailOptions.Value ?? throw new ArgumentNullException(nameof(emailOptions));

    public async Task SendEmailAsync(EmailDetails emailDetails)
    {
        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmailAddress));

        message.To.Add(new MailboxAddress("", emailDetails.RecipientEmail));

        message.Subject = emailDetails.Subject;

        message.Body = new TextPart("html")
        {
            Text = emailDetails.Body
        };

        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.Port,
                SecureSocketOptions.SslOnConnect);

            await client.AuthenticateAsync(_emailSettings.SenderEmailAddress, _emailSettings.EmailPassword);

            await client.SendAsync(message);

            await client.DisconnectAsync(true);

            logger.LogInformation("Email sent successfully to {email}", emailDetails.RecipientEmail);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error sending email");
        }
    }
}