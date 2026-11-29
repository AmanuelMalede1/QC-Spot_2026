namespace QC_Spot.Services;

public sealed class NeighborhoodInsightsOptions
{
    public const string SectionName = "NeighborhoodInsights";
    public const string ProviderName = "metro-biz-advisor";
    public const string DefaultEndpoint = "https://metro-biz-advisor-is7024-e5gcbdfqhuaddggw.mexicocentral-01.azurewebsites.net/api/history";

    public string BaseUrl { get; set; } = DefaultEndpoint;
    public int RefreshMinutes { get; set; } = 60;
    // The provider runs on a free Azure plan that sleeps when idle and can take well over
    // 10 seconds to wake, so allow 30 seconds per request.
    public int TimeoutSeconds { get; set; } = 30;
    // After a failed refresh, try again this soon instead of waiting a full RefreshMinutes.
    public int FailureRetryMinutes { get; set; } = 5;

    public TimeSpan RefreshInterval => TimeSpan.FromMinutes(Math.Max(1, RefreshMinutes));
    public TimeSpan FailureRetryInterval => TimeSpan.FromMinutes(Math.Clamp(FailureRetryMinutes, 1, Math.Max(1, RefreshMinutes)));
    public TimeSpan Timeout => TimeSpan.FromSeconds(Math.Max(1, TimeoutSeconds));
    public static TimeSpan RetryDelay => TimeSpan.FromSeconds(2);
}
