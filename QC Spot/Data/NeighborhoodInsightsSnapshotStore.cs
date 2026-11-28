using Microsoft.EntityFrameworkCore;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Data;

public sealed class NeighborhoodInsightsSnapshotStore(IDbContextFactory<QcSpotDbContext>? contextFactory = null)
{
    public async Task<(IReadOnlyList<NeighborhoodInsightSnapshot> Rows, NeighborhoodInsightRefreshState? State)> LoadAsync(CancellationToken cancellationToken)
    {
        if (contextFactory is null)
            return ([], null);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var rows = await db.NeighborhoodInsightSnapshots
            .AsNoTracking()
            .OrderByDescending(item => item.OverallScore)
            .ThenBy(item => item.Neighborhood)
            .ToListAsync(cancellationToken);
        var state = await db.NeighborhoodInsightRefreshStates
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Provider == NeighborhoodInsightsOptions.ProviderName, cancellationToken);
        return (rows, state);
    }

    public async Task SaveAsync(
        IReadOnlyList<NeighborhoodInsightSnapshot> rows,
        NeighborhoodInsightRefreshState state,
        CancellationToken cancellationToken)
    {
        if (contextFactory is null)
            return;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.NeighborhoodInsightSnapshots.ExecuteDeleteAsync(cancellationToken);
        await db.NeighborhoodInsightSnapshots.AddRangeAsync(rows, cancellationToken);
        await UpsertStateAsync(db, state, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // Saves only the refresh state (used after a failed refresh), leaving the stored rows untouched.
    public async Task SaveStateAsync(NeighborhoodInsightRefreshState state, CancellationToken cancellationToken)
    {
        if (contextFactory is null)
            return;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await UpsertStateAsync(db, state, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task UpsertStateAsync(QcSpotDbContext db, NeighborhoodInsightRefreshState state, CancellationToken cancellationToken)
    {
        var existing = await db.NeighborhoodInsightRefreshStates
            .SingleOrDefaultAsync(item => item.Provider == state.Provider, cancellationToken);
        if (existing is null)
        {
            db.NeighborhoodInsightRefreshStates.Add(state);
            return;
        }

        existing.LastAttemptedUtc = state.LastAttemptedUtc;
        existing.LastSuccessfulUtc = state.LastSuccessfulUtc;
        existing.LastErrorCategory = state.LastErrorCategory;
        existing.SnapshotUpdatedAtUtc = state.SnapshotUpdatedAtUtc;
    }
}
