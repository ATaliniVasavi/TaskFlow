using Microsoft.EntityFrameworkCore;
using TaskFlow.DataAccess;

namespace TaskFlow.API;

public sealed class RefreshTokenCleanupService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<RefreshTokenCleanupService> logger) : BackgroundService
{
    private readonly TimeSpan _interval = TimeSpan.FromHours(ReadPositiveInt(configuration, "Auth:RefreshTokenCleanupIntervalHours"));
    private readonly int _retentionDays = ReadPositiveInt(configuration, "Auth:RefreshTokenRetentionDays");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();
                var cutoff = DateTimeOffset.UtcNow.AddDays(-_retentionDays);
                var deleted = await db.RefreshTokens
                    .Where(token => (token.RevokedAt != null && token.RevokedAt < cutoff) || token.ExpiresAt < cutoff)
                    .ExecuteDeleteAsync(stoppingToken);
                if (deleted > 0) logger.LogInformation("Removed {Count} expired refresh tokens", deleted);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Refresh token cleanup failed");
            }
        }
    }

    private static int ReadPositiveInt(IConfiguration configuration, string key) =>
        int.TryParse(configuration[key], out var value) && value > 0
            ? value
            : throw new InvalidOperationException($"Configuration value '{key}' must be a positive integer.");
}
