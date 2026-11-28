using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed record NeighborhoodInsightFeedItem(
    int Id,
    string? Neighborhood,
    string? BusinessType,
    int ReportedCrimes,
    int BuildingPermits,
    decimal SafetyScore,
    decimal GrowthScore,
    decimal OverallScore,
    DateTimeOffset SavedAtUtc);

public sealed record NeighborhoodInsightsView(
    IReadOnlyList<NeighborhoodInsightSnapshot> Items,
    DateTimeOffset? UpdatedAtUtc,
    bool IsStale,
    bool HasSnapshot)
{
}

public sealed record NeighborhoodInsightsJsonItem(
    string Neighborhood,
    string BusinessType,
    int ReportedCrimes,
    int BuildingPermits,
    decimal SafetyScore,
    decimal GrowthScore,
    decimal OverallScore,
    string SavedAt);

public sealed record NeighborhoodInsightsJsonResponse(
    DateTimeOffset? UpdatedAt,
    bool IsStale,
    IReadOnlyList<NeighborhoodInsightsJsonItem> Items);
