using System.Text.Json;
using Microsoft.Extensions.Options;
using QC_Spot.Models;

namespace QC_Spot.Services;

public sealed class CensusAddressGeocoder(
    HttpClient httpClient,
    IOptions<GeocoderOptions> options,
    ILogger<CensusAddressGeocoder> logger) : IAddressGeocoder
{
    public async Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        var requestUri = $"{baseUrl}/locations/onelineaddress?address={Uri.EscapeDataString(address)}&benchmark=Public_AR_Current&format=json";

        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Address geocoder returned HTTP status {StatusCode}", (int)response.StatusCode);
                return GeocodeResult.Unavailable();
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (!document.RootElement.TryGetProperty("result", out var result) ||
                !result.TryGetProperty("addressMatches", out var matches) ||
                matches.ValueKind != JsonValueKind.Array)
            {
                logger.LogWarning("Address geocoder response did not contain address matches");
                return GeocodeResult.Unavailable();
            }

            if (matches.GetArrayLength() == 0)
            {
                return GeocodeResult.NotFound();
            }

            var match = matches[0];
            if (!match.TryGetProperty("matchedAddress", out var matchedAddressElement) ||
                !match.TryGetProperty("coordinates", out var coordinates) ||
                !coordinates.TryGetProperty("y", out var latitudeElement) ||
                !coordinates.TryGetProperty("x", out var longitudeElement) ||
                matchedAddressElement.ValueKind != JsonValueKind.String ||
                !latitudeElement.TryGetDouble(out var latitude) ||
                !longitudeElement.TryGetDouble(out var longitude) ||
                string.IsNullOrWhiteSpace(matchedAddressElement.GetString()) ||
                !double.IsFinite(latitude) || !double.IsFinite(longitude) ||
                latitude is < -90 or > 90 || longitude is < -180 or > 180)
            {
                logger.LogWarning("Address geocoder response contained unusable match data");
                return GeocodeResult.Unavailable();
            }

            return GeocodeResult.Found(matchedAddressElement.GetString()!, latitude, longitude);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Address geocoder request timed out");
            return GeocodeResult.Unavailable();
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Address geocoder request failed");
            return GeocodeResult.Unavailable();
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Address geocoder returned unreadable JSON");
            return GeocodeResult.Unavailable();
        }
    }
}
