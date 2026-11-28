using QC_Spot.Data;
using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsCatalog(
    INeighborhoodInsightsClient client,
    NeighborhoodInsightsSnapshotStore store,
    TimeProvider timeProvider,
    ILogger<NeighborhoodInsightsCatalog> logger)
{
    public const string ProviderName = NeighborhoodInsightsOptions.ProviderName;
    private readonly NeighborhoodInsightsSnapshotStore snapshotStore = store;
    private readonly SemaphoreSlim refreshGate = new(1, 1);
    private readonly object stateLock = new();
    private NeighborhoodInsightsView state = new([], null, false, false);
    private NeighborhoodInsightRefreshState refreshState = new() { Provider = ProviderName };
    private bool loaded;

    public NeighborhoodInsightsView Current
    {
        get { lock (stateLock) return state; }
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (stateLock)
        {
            if (loaded)
                return;
            loaded = true;
        }

        var persisted = await snapshotStore.LoadAsync(cancellationToken);
        lock (stateLock)
        {
            if (persisted.Rows.Count > 0 || persisted.State is not null)
            {
                refreshState = persisted.State ?? refreshState;
                state = new(persisted.Rows, refreshState.SnapshotUpdatedAtUtc, refreshState.LastErrorCategory is not null, true);
            }
        }
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!await refreshGate.WaitAsync(0, cancellationToken))
        {
            logger.LogInformation("RefreshAttempted {provider} {attempt} {eventCategory} {skippedCount}",
                ProviderName, 0, "skipped", 1);
            return;
        }

        try
        {
            var attemptTime = timeProvider.GetUtcNow();
            logger.LogInformation("RefreshAttempted {provider} {attempt} {eventCategory}",
                ProviderName, 1, "refresh");
            var feed = await client.GetInsightsAsync(cancellationToken);
            if (feed is null)
            {
                RetainStale(attemptTime, "provider-unavailable");
                return;
            }

            var rows = Normalize(feed, attemptTime);
            var nextState = new NeighborhoodInsightRefreshState
            {
                Provider = ProviderName,
                LastAttemptedUtc = attemptTime,
                LastSuccessfulUtc = attemptTime,
                SnapshotUpdatedAtUtc = attemptTime
            };

            lock (stateLock)
            {
                state = new(rows, attemptTime, false, true);
                refreshState = nextState;
            }
            logger.LogInformation("RefreshSucceeded {provider} {attempt} {eventCategory} {skippedCount}",
                ProviderName, 1, "refresh", Math.Max(0, feed.Count - rows.Count));

            try
            {
                await snapshotStore.SaveAsync(rows, nextState, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError("SnapshotSaveFailed {provider} {eventCategory} {errorCategory}",
                    ProviderName, "persistence", "save");
            }
        }
        finally
        {
            refreshGate.Release();
        }
    }

    public static IReadOnlyList<NeighborhoodInsightSnapshot> Normalize(
        IReadOnlyList<NeighborhoodInsightFeedItem> feed,
        DateTimeOffset snapshotUpdatedAtUtc)
    {
        var selected = new Dictionary<string, NeighborhoodInsightFeedItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in feed)
        {
            if (string.IsNullOrWhiteSpace(item.Neighborhood) || string.IsNullOrWhiteSpace(item.BusinessType))
                continue;
            var normalized = item with { Neighborhood = item.Neighborhood.Trim(), BusinessType = item.BusinessType.Trim() };
            var key = normalized.Neighborhood;
            if (!selected.TryGetValue(key, out var current) ||
                normalized.SavedAtUtc > current.SavedAtUtc ||
                normalized.SavedAtUtc == current.SavedAtUtc && normalized.OverallScore > current.OverallScore)
                selected[key] = normalized;
        }

        return selected.Values
            .OrderByDescending(item => item.OverallScore)
            .ThenBy(item => item.Neighborhood, StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .Select(item => new NeighborhoodInsightSnapshot
            {
                Id = item.Id,
                Neighborhood = item.Neighborhood,
                BusinessType = item.BusinessType,
                ReportedCrimes = item.ReportedCrimes,
                BuildingPermits = item.BuildingPermits,
                SafetyScore = item.SafetyScore,
                GrowthScore = item.GrowthScore,
                OverallScore = item.OverallScore,
                SavedAtUtc = item.SavedAtUtc,
                SnapshotUpdatedAtUtc = snapshotUpdatedAtUtc
            })
            .ToArray();
    }

    private void RetainStale(DateTimeOffset attemptedAt, string errorCategory)
    {
        NeighborhoodInsightsView current;
        lock (stateLock)
        {
            refreshState = new()
            {
                Provider = ProviderName,
                LastAttemptedUtc = attemptedAt,
                LastSuccessfulUtc = refreshState.LastSuccessfulUtc,
                LastErrorCategory = errorCategory,
                SnapshotUpdatedAtUtc = refreshState.SnapshotUpdatedAtUtc
            };
            current = state;
            state = current.HasSnapshot
                ? current with { IsStale = true }
                : new([], null, false, false);
        }

        if (current.HasSnapshot)
            logger.LogWarning("StaleDataRetained {provider} {eventCategory} {errorCategory}",
                ProviderName, "refresh", errorCategory);
        else
            logger.LogWarning("DataUnavailable {provider} {eventCategory} {errorCategory}",
                ProviderName, "refresh", errorCategory);
    }
}
