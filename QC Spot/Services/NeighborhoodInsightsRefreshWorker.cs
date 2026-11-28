using Microsoft.Extensions.Options;

namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsRefreshWorker(
    NeighborhoodInsightsCatalog catalog,
    IOptions<NeighborhoodInsightsOptions> options,
    ILogger<NeighborhoodInsightsRefreshWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // A failed snapshot load must not stop the host (BackgroundService exceptions stop the app by default);
        // the first refresh below still fills the section from the live feed.
        try
        {
            await catalog.LoadAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            logger.LogError("SnapshotLoadFailed {provider} {eventCategory} {errorCategory}",
                NeighborhoodInsightsOptions.ProviderName, "persistence", "load");
        }
        await RefreshSafely(stoppingToken);
        using var timer = new PeriodicTimer(options.Value.RefreshInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RefreshSafely(stoppingToken);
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
