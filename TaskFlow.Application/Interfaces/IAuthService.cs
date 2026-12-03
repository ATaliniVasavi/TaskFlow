using TaskFlow.CoreModels.Dtos.Auth;

namespace TaskFlow.Application.Interfaces;

public interface IAuthService
{
    Task<AuthTokenResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthTokenResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthTokenResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<AuthTokenResult> RefreshSessionAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task RevokeRefreshTokenAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task<string?> RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken = default);
    Task VerifyPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(string email, string otp, string newPassword, CancellationToken cancellationToken = default);
}
