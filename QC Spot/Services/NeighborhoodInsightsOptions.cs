namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsOptions
{
    public const string SectionName = "NeighborhoodInsights";
    public const string ProviderName = "metro-biz-advisor";
    public const string DefaultEndpoint = "https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history";

    public string BaseUrl { get; set; } = DefaultEndpoint;
    public int RefreshMinutes { get; set; } = 60;
    public int TimeoutSeconds { get; set; } = 10;

    public TimeSpan RefreshInterval => TimeSpan.FromMinutes(Math.Max(1, RefreshMinutes));
    public TimeSpan Timeout => TimeSpan.FromSeconds(Math.Max(1, TimeoutSeconds));
    public static TimeSpan RetryDelay => TimeSpan.FromSeconds(2);
}
