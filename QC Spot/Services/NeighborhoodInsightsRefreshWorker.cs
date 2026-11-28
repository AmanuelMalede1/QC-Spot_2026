using Microsoft.Extensions.Options;

namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsRefreshWorker(
    NeighborhoodInsightsCatalog catalog,
    IOptions<NeighborhoodInsightsOptions> options,
    ILogger<NeighborhoodInsightsRefreshWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await catalog.LoadAsync(stoppingToken);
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
            logger.LogError("Neighborhood insights refresh worker failed for provider {Provider} with {ErrorCategory}", NeighborhoodInsightsOptions.ProviderName, "worker");
        }
    }
}
