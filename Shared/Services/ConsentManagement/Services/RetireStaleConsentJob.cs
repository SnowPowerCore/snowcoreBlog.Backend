using snowcoreBlog.Backend.ConsentManagement.Interfaces.Repositories.Marten;
using snowcoreBlog.PublicApi.Constants;
using TickerQ.Utilities.Base;
using TickerQ.Utilities.Interfaces;

namespace snowcoreBlog.Backend.ConsentManagement.Services;

/// <summary>
/// GDPR storage-limitation pass: deletes consent records that were not
/// refreshed within <see cref="CookieConsentConstants.CookieMaxAgeDays"/>
/// (their consent cookie has expired, so the record no longer has a subject).
/// Hard bulk delete on purpose — consent evidence must not survive as a
/// soft-delete tombstone beyond its retention window.
/// </summary>
public sealed class RetireStaleConsentJob(
    IServiceScopeFactory scopeFactory,
    ILogger<RetireStaleConsentJob> logger) : ITickerFunction
{
    /// <summary>Daily at 03:00 (6-field TickerQ cron: seconds first).</summary>
    public const string DailyCronExpression = "0 0 3 * * *";

    public async Task ExecuteAsync(TickerFunctionContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<ICookieConsentRepository>();

            var retired = await repository.RemoveStaleAsync(
                DateTimeOffset.UtcNow.AddDays(-CookieConsentConstants.CookieMaxAgeDays),
                cancellationToken);

            if (retired > 0)
            {
                logger.LogInformation("Retired {Count} stale cookie consent records past their retention window.", retired);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Host shutdown
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Consent retention pass failed; retrying on next schedule.");
        }
    }
}