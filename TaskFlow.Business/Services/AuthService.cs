using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Dtos.Auth;
using TaskFlow.CoreModels.Entities;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Authentication;

namespace TaskFlow.Business.Services;

public sealed class AuthService(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher,
    IConfiguration configuration) : IAuthService
{
    private const string MemberRole = "Member";

    public async Task<AuthTokenResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var normalizedEmail = NormalizeEmail(email);
        if (await unitOfWork.Users.Query().AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
            throw new InvalidOperationException("An account with this email already exists.");

        var passwordProblem = ValidatePassword(request.Password);
        if (passwordProblem is not null) throw new ArgumentException(passwordProblem);

        var role = await unitOfWork.Roles.Query().FirstOrDefaultAsync(item => item.Name == MemberRole, cancellationToken);
        if (role is null)
        {
            role = new Role { Name = MemberRole };
            await unitOfWork.Roles.AddAsync(role, cancellationToken);
        }

        var user = new User
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            DisplayName = request.DisplayName.Trim()
        };
        user.PasswordHash = passwordHasher.Hash(request.Password);
        await unitOfWork.Users.AddAsync(user, cancellationToken);
        await unitOfWork.UserRoles.AddAsync(new UserRole { User = user, Role = role }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await CreateSessionAsync(user, [MemberRole], cancellationToken);
    }

    public async Task<AuthTokenResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null || !user.IsActive)
            throw new AuthenticationException("Email or password is incorrect.");

        var now = DateTimeOffset.UtcNow;
        if (user.LockoutEndsAt > now)
            throw new AuthenticationException("This account is temporarily locked. Try again later.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.FailedLoginAttempts = 0;
                user.LockoutEndsAt = now.AddMinutes(15);
            }
            unitOfWork.Users.Update(user);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationException("Email or password is incorrect.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndsAt = null;
        unitOfWork.Users.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var roles = await (from userRole in unitOfWork.UserRoles.Query()
                     join role in unitOfWork.Roles.Query() on userRole.RoleId equals role.Id
                     where userRole.UserId == user.Id
                     select role.Name).ToArrayAsync(cancellationToken);
        return await CreateSessionAsync(user, roles, cancellationToken);
    }

    public async Task<AuthTokenResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User account was not found.");
        if (!user.IsActive) throw new UnauthorizedAccessException("This account is inactive.");

        var displayName = request.DisplayName.Trim();
        if (displayName.Length < 2) throw new ArgumentException("Display name must contain at least 2 characters.");
        var changingPassword = !string.IsNullOrWhiteSpace(request.NewPassword);
        if (changingPassword)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || !passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
                throw new AuthenticationException("Current password is incorrect.");
            var passwordProblem = ValidatePassword(request.NewPassword!);
            if (passwordProblem is not null) throw new ArgumentException(passwordProblem);
            user.PasswordHash = passwordHasher.Hash(request.NewPassword!);
        }
        else if (!string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            throw new ArgumentException("Enter a new password to change your password.");
        }

        user.DisplayName = displayName;
        unitOfWork.Users.Update(user);
        var roles = await (from userRole in unitOfWork.UserRoles.Query()
                     join role in unitOfWork.Roles.Query() on userRole.RoleId equals role.Id
                     where userRole.UserId == user.Id
                     select role.Name).ToArrayAsync(cancellationToken);
        if (changingPassword) await RevokeAllRefreshTokensAsync(user.Id, DateTimeOffset.UtcNow, cancellationToken);
        else await unitOfWork.SaveChangesAsync(cancellationToken);
        return await CreateSessionAsync(user, roles, cancellationToken);
    }

    public async Task<AuthTokenResult> RefreshSessionAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) throw new AuthenticationException("A refresh token is required. Please sign in again.");

        var tokenHash = HashToken(refreshToken);
        var savedToken = await unitOfWork.RefreshTokens.Query().Include(token => token.User)
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (savedToken is null) throw new AuthenticationException("The refresh token is invalid. Please sign in again.");

        var now = DateTimeOffset.UtcNow;
        if (savedToken.RevokedAt is not null)
        {
            // A used token appearing again can mean it was copied. End all sessions for that account.
            var activeTokens = await unitOfWork.RefreshTokens.Query()
                .Where(token => token.UserId == savedToken.UserId && token.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var activeToken in activeTokens)
            {
                activeToken.RevokedAt = now;
                unitOfWork.RefreshTokens.Update(activeToken);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationException("This session has already been refreshed. Please sign in again.");
        }

        if (savedToken.ExpiresAt <= now || !savedToken.User.IsActive)
            throw new AuthenticationException("The refresh token has expired. Please sign in again.");

        var roles = await (from userRole in unitOfWork.UserRoles.Query()
                           join role in unitOfWork.Roles.Query() on userRole.RoleId equals role.Id
                           where userRole.UserId == savedToken.UserId
                           select role.Name).ToArrayAsync(cancellationToken);
        var nextRefreshToken = CreateRefreshToken();
        var nextRefreshHash = HashToken(nextRefreshToken);
        savedToken.RevokedAt = now;
        savedToken.ReplacedByTokenHash = nextRefreshHash;
        unitOfWork.RefreshTokens.Update(savedToken);
        var nextTokenExpiry = now.AddDays(RefreshTokenLifetimeDays);
        await unitOfWork.RefreshTokens.AddAsync(new RefreshToken
        {
            UserId = savedToken.UserId,
            TokenHash = nextRefreshHash,
            ExpiresAt = nextTokenExpiry
        }, cancellationToken);

        var access = CreateResponse(savedToken.User, roles);
        try
        {
            // RevokedAt is a concurrency token, so only one simultaneous refresh can rotate this row.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AuthenticationException("This session was already refreshed. Please sign in again.");
        }
        return new AuthTokenResult(access, nextRefreshToken, nextTokenExpiry);
    }

    public async Task RevokeRefreshTokenAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var token = await unitOfWork.RefreshTokens.Query().FirstOrDefaultAsync(item => item.TokenHash == HashToken(refreshToken), cancellationToken);
        if (token is null || token.RevokedAt is not null) return;
        token.RevokedAt = DateTimeOffset.UtcNow;
        unitOfWork.RefreshTokens.Update(token);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail && item.IsActive, cancellationToken);
        if (user is null) return null;

        var now = DateTimeOffset.UtcNow;
        var pendingOtps = await unitOfWork.PasswordResetOtps.Query()
            .Where(item => item.UserId == user.Id && item.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var pending in pendingOtps)
        {
            pending.UsedAt = now;
            unitOfWork.PasswordResetOtps.Update(pending);
        }

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        await unitOfWork.PasswordResetOtps.AddAsync(new PasswordResetOtp
        {
            UserId = user.Id,
            OtpHash = passwordHasher.Hash(otp),
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(10)
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return otp;
    }

    public async Task ResetPasswordAsync(string email, string otp, string newPassword, CancellationToken cancellationToken = default)
    {
        var passwordProblem = ValidatePassword(newPassword);
        if (passwordProblem is not null) throw new ArgumentException(passwordProblem);

        var normalizedEmail = NormalizeEmail(email);
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail && item.IsActive, cancellationToken);
        if (user is null) throw new AuthenticationException("The code is invalid or expired.");

        var now = DateTimeOffset.UtcNow;
        var reset = await unitOfWork.PasswordResetOtps.Query()
            .Where(item => item.UserId == user.Id && item.UsedAt == null)
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (reset is null || reset.ExpiresAt <= now || reset.FailedAttempts >= 5)
            throw new AuthenticationException("The code is invalid or expired.");

        if (!passwordHasher.Verify(otp, reset.OtpHash))
        {
            reset.FailedAttempts++;
            unitOfWork.PasswordResetOtps.Update(reset);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationException("The code is invalid or expired.");
        }

        user.PasswordHash = passwordHasher.Hash(newPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEndsAt = null;
        unitOfWork.Users.Update(user);
        await RevokeAllRefreshTokensAsync(user.Id, now, cancellationToken);
        foreach (var pending in unitOfWork.PasswordResetOtps.Query().Where(item => item.UserId == user.Id && item.UsedAt == null))
        {
            pending.UsedAt = now;
            unitOfWork.PasswordResetOtps.Update(pending);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task VerifyPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);
        var user = await unitOfWork.Users.Query().FirstOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail && item.IsActive, cancellationToken);
        if (user is null) throw new AuthenticationException("The code is invalid or expired.");

        var now = DateTimeOffset.UtcNow;
        var reset = await unitOfWork.PasswordResetOtps.Query()
            .Where(item => item.UserId == user.Id && item.UsedAt == null)
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (reset is null || reset.ExpiresAt <= now || reset.FailedAttempts >= 5)
            throw new AuthenticationException("The code is invalid or expired.");

        if (passwordHasher.Verify(otp, reset.OtpHash)) return;

        reset.FailedAttempts++;
        unitOfWork.PasswordResetOtps.Update(reset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        throw new AuthenticationException("The code is invalid or expired.");
    }

    private async Task<AuthTokenResult> CreateSessionAsync(User user, IReadOnlyList<string> roles, CancellationToken cancellationToken)
    {
        var refreshToken = CreateRefreshToken();
        var expiresAt = DateTimeOffset.UtcNow.AddDays(RefreshTokenLifetimeDays);
        await unitOfWork.RefreshTokens.AddAsync(new RefreshToken { UserId = user.Id, TokenHash = HashToken(refreshToken), ExpiresAt = expiresAt }, cancellationToken);
        var response = CreateResponse(user, roles);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AuthTokenResult(response, refreshToken, expiresAt);
    }

    private AuthResponse CreateResponse(User user, IReadOnlyList<string> roles)
    {
        var issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is required.");
        var audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is required.");
        var key = configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
        var keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < 32) throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");
        var minutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var configuredMinutes)
            ? Math.Clamp(configuredMinutes, 5, 1440)
            : throw new InvalidOperationException("Jwt:AccessTokenMinutes is required.");

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(minutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, audience, claims, expires: expiresAt.UtcDateTime, signingCredentials: credentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthResponse(accessToken, expiresAt, user.Id, user.DisplayName, user.Email, roles);
    }

    private async Task RevokeAllRefreshTokensAsync(int userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var activeTokens = await unitOfWork.RefreshTokens.Query()
            .Where(item => item.UserId == userId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
            unitOfWork.RefreshTokens.Update(token);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private int RefreshTokenLifetimeDays => int.TryParse(configuration["Jwt:RefreshTokenDays"], out var days)
        ? Math.Clamp(days, 1, 90)
        : throw new InvalidOperationException("Jwt:RefreshTokenDays is required.");
    private static string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    private static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static string? ValidatePassword(string password)
    {
        if (password.Length < 8) return "Password must contain at least 8 characters.";
        if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
            return "Password must include an uppercase letter, a lowercase letter, and a number.";
        return null;
    }
}

