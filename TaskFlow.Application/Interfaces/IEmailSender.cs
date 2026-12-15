namespace TaskFlow.Application.Interfaces;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default);
}
