using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace QC_Spot.Services;

public interface INeighborhoodInsightsClient
{
    Task<IReadOnlyList<NeighborhoodInsightFeedItem>?> GetInsightsAsync(CancellationToken cancellationToken);
}

public sealed class NeighborhoodInsightsClient(
    HttpClient httpClient,
    IOptions<NeighborhoodInsightsOptions> options,
    ILogger<NeighborhoodInsightsClient> logger) : INeighborhoodInsightsClient
{
    public async Task<IReadOnlyList<NeighborhoodInsightFeedItem>?> GetInsightsAsync(CancellationToken cancellationToken)
    {
        var endpoint = options.Value.BaseUrl;
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            int? statusCode = null;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
                request.Headers.Accept.ParseAdd("application/json");
                using var response = await httpClient.SendAsync(request, cancellationToken);
                statusCode = (int)response.StatusCode;
                if (response.IsSuccessStatusCode)
                {
                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                    return Parse(document.RootElement);
                }

                var errorCategory = IsTransient(response.StatusCode) ? "transient-http" : "http-status";
                LogFailure(attempt, errorCategory, statusCode);
                if (!IsTransient(response.StatusCode) || attempt == 2)
                    return null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                LogFailure(attempt, "timeout", statusCode);
                if (attempt == 2)
                    return null;
            }
            catch (HttpRequestException)
            {
                LogFailure(attempt, "network", statusCode);
                if (attempt == 2)
                    return null;
            }
            catch (JsonException)
            {
                LogFailure(attempt, "invalid-response", statusCode);
                return null;
            }

            await Task.Delay(NeighborhoodInsightsOptions.RetryDelay, cancellationToken);
        }

        return null;
    }

    public static IReadOnlyList<NeighborhoodInsightFeedItem> Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Array)
            throw new JsonException("Expected an array.");

        var items = new List<NeighborhoodInsightFeedItem>();
        foreach (var element in root.EnumerateArray())
        {
            try
            {
                var neighborhood = element.GetProperty("neighborhood").GetString();
                var businessType = element.GetProperty("businessType").GetString();
                var savedText = element.GetProperty("savedAtUtc").GetString();
                if (string.IsNullOrWhiteSpace(neighborhood) || string.IsNullOrWhiteSpace(businessType) || string.IsNullOrWhiteSpace(savedText))
                    continue;

                if (!decimal.TryParse(element.GetProperty("safetyScore").ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var safetyScore) ||
                    !decimal.TryParse(element.GetProperty("growthScore").ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var growthScore) ||
                    !decimal.TryParse(element.GetProperty("overallScore").ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var overallScore) ||
                    safetyScore is < 0 or > 100 || growthScore is < 0 or > 100 || overallScore is < 0 or > 100 ||
                    !DateTimeOffset.TryParse(savedText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var savedAtUtc))
                    continue;

                items.Add(new NeighborhoodInsightFeedItem(
                    element.GetProperty("id").GetInt32(),
                    neighborhood.Trim(),
                    businessType.Trim(),
                    element.GetProperty("reportedCrimes").GetInt32(),
                    element.GetProperty("buildingPermits").GetInt32(),
                    safetyScore,
                    growthScore,
                    overallScore,
                    savedAtUtc));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException or JsonException or OverflowException)
            {
            }
        }

        return items;
    }

    private void LogFailure(int attempt, string errorCategory, int? statusCode) =>
        logger.LogWarning("Neighborhood insights refresh failed for provider {Provider} on attempt {Attempt}: {ErrorCategory} {StatusCode}",
            NeighborhoodInsightsOptions.ProviderName, attempt, errorCategory, statusCode);

    private static bool IsTransient(HttpStatusCode statusCode) =>
        (int)statusCode >= 500 || statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
}
