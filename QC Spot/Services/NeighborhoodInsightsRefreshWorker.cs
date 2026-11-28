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
        using var timer = new PeriodicTimer(options.Value.RefreshInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            // Retries a snapshot load that failed earlier; does nothing once a load or refresh has succeeded.
            await LoadSafely(stoppingToken);
            await RefreshSafely(stoppingToken);
        }
    }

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
