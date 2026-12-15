using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using TaskFlow.Application.Interfaces;

namespace TaskFlow.API;

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Username"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Password"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:FromEmail"]);

    public async Task SendPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("SMTP email settings are not configured.");

        var host = configuration["Email:Smtp:Host"]!;
        var port = int.TryParse(configuration["Email:Smtp:Port"], out var configuredPort) ? configuredPort : 587;
        var username = configuration["Email:Smtp:Username"]!;
        var password = configuration["Email:Smtp:Password"]!;
        var fromEmail = configuration["Email:Smtp:FromEmail"]!;
        var fromName = configuration["Email:Smtp:FromName"] ?? "TaskFlow";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = "Your TaskFlow password reset code";
        message.Body = new TextPart("plain")
        {
            Text = $"Your password reset code is {otp}.\n\nIt expires in 10 minutes. If you did not request this code, you can ignore this email."
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, cancellationToken);
        await client.AuthenticateAsync(username, password, cancellationToken);
        await client.SendAsync(new SendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

