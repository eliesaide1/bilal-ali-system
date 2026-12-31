using Salon.Application;
using Salon.Application.Services;
using Salon.Infrastructure;

namespace Salon.Api;

/// <summary>
/// Runs for as long as the API runs: every few seconds it asks the website for new feedback
/// and saves it in the database, where the admin sees it.
/// </summary>
public class FeedbackSyncWorker(IServiceScopeFactory scopes, IFeedbackInbox inbox, FeedbackSettings settings, ILogger<FeedbackSyncWorker> logger) : BackgroundService
{
    // The quick "anything new?" question is asked every time; everything waiting is looked at this often.
    private static readonly TimeSpan FullCheckEvery = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        if (!inbox.IsConfigured)
        {
            logger.LogInformation("Feedback from the website is not collected: set Feedback:Url and Feedback:Key in appsettings.json");
            return;
        }

        TimeSpan every = TimeSpan.FromSeconds(Math.Clamp(settings.PollSeconds, 10, 3600));
        DateTime lastFullCheck = DateTime.MinValue;
        string? lastError = null;
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                bool full = DateTime.UtcNow - lastFullCheck >= FullCheckEvery;
                await using var scope = scopes.CreateAsyncScope();
                int added = await scope.ServiceProvider.GetRequiredService<FeedbackService>().CollectAsync(full, stopping);
                if (full) lastFullCheck = DateTime.UtcNow;
                if (added > 0) logger.LogInformation("Feedback: {Count} new message(s) from the website", added);
                if (lastError is not null) logger.LogInformation("Feedback: the website can be reached again");
                lastError = null;
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // No internet for an hour must not write the same line 120 times.
                if (ex.Message != lastError) logger.LogWarning("Feedback: could not collect from the website: {Error}", ex.Message);
                lastError = ex.Message;
            }

            try
            {
                await Task.Delay(every, stopping);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
