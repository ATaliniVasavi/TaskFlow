using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels;
using TaskFlow.CoreModels.Dtos.Auth;

namespace TaskFlow.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService, IWebHostEnvironment environment, IEmailSender emailSender) : ControllerBase
{
    private const string RefreshCookieName = "taskflow.refresh";

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<GenericResponse<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var session = await authService.RegisterAsync(request, cancellationToken);
        SetRefreshCookie(session);
        return new GenericResponse<AuthResponse> { Status = true, Data = session.Response, Message = "Account created." };
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<GenericResponse<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var session = await authService.LoginAsync(request, cancellationToken);
        SetRefreshCookie(session);
        return new GenericResponse<AuthResponse> { Status = true, Data = session.Response, Message = "Signed in." };
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<GenericResponse<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshCookieName] ?? string.Empty;
        var session = await authService.RefreshSessionAsync(refreshToken, cancellationToken);
        SetRefreshCookie(session);
        return new GenericResponse<AuthResponse> { Status = true, Data = session.Response, Message = "Session refreshed." };
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<GenericResponse<bool>> Logout(CancellationToken cancellationToken)
    {
        await authService.RevokeRefreshTokenAsync(Request.Cookies[RefreshCookieName], cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Signed out." };
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<GenericResponse<PasswordResetStartResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment() && !emailSender.IsConfigured)
            throw new InvalidOperationException("Password reset email delivery is not configured on this server.");

        var otp = await authService.RequestPasswordResetOtpAsync(request.Email, cancellationToken);
        if (otp is not null && emailSender.IsConfigured)
            await emailSender.SendPasswordResetOtpAsync(request.Email, otp, cancellationToken);

        var message = "If an active account matches that email, a reset code has been generated.";
        return new GenericResponse<PasswordResetStartResponse>
        {
            Status = true,
            Data = new PasswordResetStartResponse(message, environment.IsDevelopment() && !emailSender.IsConfigured ? otp : null),
            Message = message
        };
    }

    [AllowAnonymous]
    [HttpPost("verify-reset-otp")]
    public async Task<GenericResponse<bool>> VerifyResetOtp(VerifyPasswordResetOtpRequest request, CancellationToken cancellationToken)
    {
        await authService.VerifyPasswordResetOtpAsync(request.Email, request.Otp, cancellationToken);
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Reset code verified." };
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<GenericResponse<bool>> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request.Email, request.Otp, request.NewPassword, cancellationToken);
        return new GenericResponse<bool> { Status = true, Data = true, Message = "Password updated." };
    }

    [Authorize]
    [HttpGet("me")]
    public GenericResponse<CurrentUserResponse> Me()
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException("A valid user identity is required.");
        var user = new CurrentUserResponse(userId, User.Identity?.Name,
            User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email"),
            User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray());
        return new GenericResponse<CurrentUserResponse> { Status = true, Data = user, Message = "Account loaded." };
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<GenericResponse<AuthResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            throw new UnauthorizedAccessException("A valid user identity is required.");

        var session = await authService.UpdateProfileAsync(userId, request, cancellationToken);
        SetRefreshCookie(session);
        return new GenericResponse<AuthResponse> { Status = true, Data = session.Response, Message = "Account updated." };
    }

    private void SetRefreshCookie(AuthTokenResult session) => Response.Cookies.Append(RefreshCookieName, session.RefreshToken, new CookieOptions
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/v1/auth",
        Expires = session.RefreshTokenExpiresAt
    });

    private CookieOptions RefreshCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/v1/auth"
    };
}

