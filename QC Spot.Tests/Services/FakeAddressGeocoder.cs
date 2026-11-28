using QC_Spot.Models;

namespace QC_Spot.Services;

internal sealed class FakeAddressGeocoder : IAddressGeocoder
{
    private readonly Func<string, GeocodeResult> _resolver;

    public FakeAddressGeocoder(Func<string, GeocodeResult>? resolver = null)
    {
        _resolver = resolver ?? (_ => GeocodeResult.Found("123 MAIN ST, CINCINNATI, OH 45220", 39.1018, -84.5120));
    }

    public int CallCount { get; private set; }
    public string? LastAddress { get; private set; }
    public CancellationToken LastCancellationToken { get; private set; }

    public Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        CallCount++;
        LastAddress = address;
        LastCancellationToken = cancellationToken;
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_resolver(address));
    }
}
