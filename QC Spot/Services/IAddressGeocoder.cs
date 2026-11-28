using QC_Spot.Models;

namespace QC_Spot.Services;

public interface IAddressGeocoder
{
    Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default);
}
