using System.Text.Json;
using Microsoft.Extensions.Options;
using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class CensusAddressGeocoder(
    HttpClient httpClient,
    IOptions<GeocoderOptions> options,
    ILogger<CensusAddressGeocoder> logger) : IAddressGeocoder
{
    public static string BuildRequestUri(string baseUrl, string address) =>
        $"{baseUrl.TrimEnd('/')}/locations/onelineaddress?address={Uri.EscapeDataString(address)}&benchmark=Public_AR_Current&format=json";

    public async Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        var requestUri = BuildRequestUri(options.Value.BaseUrl, address.Trim());

        // FR-009 / contract: logs carry only a failure category or status code. Exception objects are
        // never logged, because their messages can include the request URL, which holds the address.
        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                LogFailure("http-status", (int)response.StatusCode);
                return GeocodeResult.Unavailable();
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (!TryGetObject(document.RootElement, "result", out var result) ||
                !result.TryGetProperty("addressMatches", out var matches) ||
                matches.ValueKind != JsonValueKind.Array)
            {
                LogFailure("invalid-schema");
                return GeocodeResult.Unavailable();
            }

            if (matches.GetArrayLength() == 0)
                return GeocodeResult.NotFound();

            // The first match is authoritative when more than one is returned.
            var match = matches[0];
            if (match.ValueKind != JsonValueKind.Object ||
                !match.TryGetProperty("matchedAddress", out var matchedAddressElement) ||
                matchedAddressElement.ValueKind != JsonValueKind.String ||
                !TryGetObject(match, "coordinates", out var coordinates) ||
                !TryGetNumber(coordinates, "y", out var latitude) ||
                !TryGetNumber(coordinates, "x", out var longitude) ||
                !double.IsFinite(latitude) || !double.IsFinite(longitude) ||
                latitude is < -90 or > 90 || longitude is < -180 or > 180)
            {
                LogFailure("invalid-match");
                return GeocodeResult.Unavailable();
            }

            var matchedAddress = matchedAddressElement.GetString();
            if (string.IsNullOrWhiteSpace(matchedAddress))
            {
                LogFailure("invalid-match");
                return GeocodeResult.Unavailable();
            }

            return DistanceCalculator.IsWithinCincinnatiArea(latitude, longitude)
                ? GeocodeResult.Found(matchedAddress, latitude, longitude)
                : GeocodeResult.OutsideArea(matchedAddress, latitude, longitude);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout elapsed. A cancelled request (the browser went away) is not caught
            // here and propagates to the caller instead of being reported as a timeout.
            LogFailure("timeout");
            return GeocodeResult.Unavailable();
        }
        catch (HttpRequestException)
        {
            LogFailure("network");
            return GeocodeResult.Unavailable();
        }
        catch (JsonException)
        {
            LogFailure("invalid-json");
            return GeocodeResult.Unavailable();
        }
    }

    private void LogFailure(string errorType, int? statusCode = null) =>
        logger.LogWarning("Address geocoder failed: {ErrorType} {StatusCode}", errorType, statusCode);

    // TryGetProperty throws on a non-object, so the kind is checked first; a JSON array, string, or
    // null where an object belongs is treated as an unusable response instead of crashing the page.
    private static bool TryGetObject(JsonElement parent, string name, out JsonElement value)
    {
        value = default;
        return parent.ValueKind == JsonValueKind.Object &&
               parent.TryGetProperty(name, out value) &&
               value.ValueKind == JsonValueKind.Object;
    }

    private static bool TryGetNumber(JsonElement parent, string name, out double value)
    {
        value = 0;
        return parent.TryGetProperty(name, out var element) &&
               element.ValueKind == JsonValueKind.Number &&
               element.TryGetDouble(out value);
    }
}
