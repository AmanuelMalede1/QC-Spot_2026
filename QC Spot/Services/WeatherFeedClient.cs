using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace QC_Spot.Services;

public sealed class WeatherFeedClient(
    HttpClient httpClient,
    IOptions<WeatherOptions> options,
    ILogger<WeatherFeedClient> logger)
{
    // Returns the parsed hourly periods, or null when the provider failed (the caller keeps its previous
    // snapshot). At most one retry, and only for transient failures (FR-018 / CHK018).
    public async Task<IReadOnlyList<HourlyForecastPeriod>?> GetHourlyForecastAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var userAgent = WeatherUserAgent.Build(settings);
        if (userAgent is null)
        {
            logger.LogWarning("Weather refresh skipped for provider {Provider}: {ErrorType}", WeatherProvider.Name, "missing-user-agent");
            return null;
        }

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            string errorType;
            int? statusCode = null;
            TimeSpan? retryAfter = null;
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, settings.Endpoint);
                // FR-002: the configured application name and contact go on every attempt.
                request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
                request.Headers.Accept.ParseAdd("application/geo+json");
                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                    var periods = ParsePeriods(document.RootElement, out var skipped);
                    if (skipped > 0)
                        logger.LogInformation("Skipped {SkippedCount} malformed forecast periods from {Provider}", skipped, WeatherProvider.Name);
                    return periods;
                }

                errorType = "http-status";
                statusCode = (int)response.StatusCode;
                retryAfter = response.Headers.RetryAfter?.Delta;
                if (!IsTransient(response.StatusCode))
                {
                    Log(attempt, errorType, statusCode);
                    return null;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // CHK030: shutdown or interruption stops at once, with no retry and no error log.
                throw;
            }
            catch (OperationCanceledException)
            {
                errorType = "timeout";
            }
            catch (HttpRequestException)
            {
                errorType = "network";
            }
            catch (JsonException)
            {
                errorType = "invalid-json";
            }

            Log(attempt, errorType, statusCode);
            if (attempt == 1)
                await Task.Delay(RetryDelay(settings, retryAfter), cancellationToken); // cancellation still stops at once
        }

        return null;
    }

    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(30);

    // Retry-After from weather.gov (e.g. with a 429) wins over the configured pause, capped so a
    // refresh can't stall for long.
    public static TimeSpan RetryDelay(WeatherOptions settings, TimeSpan? retryAfter)
    {
        var delay = retryAfter ?? TimeSpan.FromSeconds(Math.Max(0, settings.RetryDelaySeconds));
        return delay < TimeSpan.Zero ? TimeSpan.Zero : delay > MaxRetryDelay ? MaxRetryDelay : delay;
    }

    // CHK019: provider, attempt, error type, and status code only — no URLs, contact, bodies, or exception text.
    private void Log(int attempt, string errorType, int? statusCode) =>
        logger.LogWarning("Weather refresh failed for provider {Provider} on attempt {Attempt}: {ErrorType} {StatusCode}",
            WeatherProvider.Name, attempt, errorType, statusCode);

    public static IReadOnlyList<HourlyForecastPeriod> ParsePeriods(JsonElement root, out int skipped)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("properties", out var properties) ||
            properties.ValueKind != JsonValueKind.Object ||
            !properties.TryGetProperty("periods", out var periods) ||
            periods.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Invalid forecast schema.");
        }

        skipped = 0;
        var result = new List<HourlyForecastPeriod>();
        foreach (var period in periods.EnumerateArray())
        {
            try
            {
                var start = period.GetProperty("startTime").GetDateTimeOffset().ToUniversalTime();
                var end = period.GetProperty("endTime").GetDateTimeOffset().ToUniversalTime();
                var precipitation = period.GetProperty("probabilityOfPrecipitation").GetProperty("value").GetInt32();
                var temperature = period.GetProperty("temperature").GetInt32();
                var shortForecast = period.GetProperty("shortForecast").GetString();
                var unit = period.GetProperty("temperatureUnit").GetString();
                if (end <= start || string.IsNullOrWhiteSpace(shortForecast) || string.IsNullOrWhiteSpace(unit))
                {
                    skipped++;
                    continue;
                }
                result.Add(new HourlyForecastPeriod(start, end, temperature, unit, precipitation, shortForecast));
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException or JsonException)
            {
                skipped++;
            }
        }

        return result;
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        (int)statusCode >= 500 || statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
}

public static class WeatherUserAgent
{
    // "QC Spot (contact)"; null when either part is missing, so no request goes out without it.
    public static string? Build(WeatherOptions options) =>
        string.IsNullOrWhiteSpace(options.ApplicationName) || string.IsNullOrWhiteSpace(options.Contact)
            ? null
            : $"{options.ApplicationName.Trim()} ({options.Contact.Trim()})";
}

public static class WeatherForecastMatcher
{
    // FR-005: first valid period in provider order with startTime <= game start < endTime, compared in UTC.
    public static HourlyForecastPeriod? Match(IEnumerable<HourlyForecastPeriod> periods, DateTimeOffset gameStart)
    {
        var start = gameStart.ToUniversalTime();
        return periods.FirstOrDefault(period => period.StartUtc <= start && start < period.EndUtc);
    }

    // FR-008 / FR-009: more than 20 means rain gear.
    public static string PrecipitationGuidance(int probability) => probability > 20
        ? WeatherProvider.RainGearMessage
        : WeatherProvider.NoRainMessage;
}
