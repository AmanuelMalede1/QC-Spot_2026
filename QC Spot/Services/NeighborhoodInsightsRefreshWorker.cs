using Microsoft.Extensions.Options;

namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsRefreshWorker(
    NeighborhoodInsightsCatalog catalog,
    IOptions<NeighborhoodInsightsOptions> options,
    ILogger<NeighborhoodInsightsRefreshWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LoadSafely(stoppingToken);
        await RefreshSafely(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(NextDelay(catalog.Current, options.Value), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            // Retries a snapshot load that failed earlier; does nothing once a load or refresh has succeeded.
            await LoadSafely(stoppingToken);
            await RefreshSafely(stoppingToken);
        }
    }

    // Fresh data waits the normal refresh interval; missing or stale data (the last refresh failed)
    // is retried sooner so the section doesn't stay empty for an hour after one slow response.
    public static TimeSpan NextDelay(NeighborhoodInsightsView current, NeighborhoodInsightsOptions options) =>
        current.HasSnapshot && !current.IsStale ? options.RefreshInterval : options.FailureRetryInterval;

    // A failed snapshot load must not stop the host (BackgroundService exceptions stop the app by default);
    // the refresh that follows still fills the section from the live feed.
    private async Task LoadSafely(CancellationToken cancellationToken)
    {
        try
        {
            await catalog.LoadAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            logger.LogError("SnapshotLoadFailed {provider} {eventCategory} {errorCategory}",
                NeighborhoodInsightsOptions.ProviderName, "persistence", "load");
        }
    }

    private async Task RefreshSafely(CancellationToken cancellationToken)
    {
        try
        {
            await catalog.RefreshAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            logger.LogError("DataUnavailable {provider} {eventCategory} {errorCategory}",
                NeighborhoodInsightsOptions.ProviderName, "worker", "worker");
        }
    }
}
