using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using QC_Spot.Models;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class CensusAddressGeocoderTests
{
    [TestMethod]
    public async Task FirstMatchProvidesMatchedAddressAndCoordinates()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                result = new
                {
                    addressMatches = new[]
                    {
                        new { matchedAddress = "412 ELM ST, CINCINNATI, OH 45220", coordinates = new { x = -84.5, y = 39.1 } },
                        new { matchedAddress = "Second match", coordinates = new { x = -85.0, y = 39.5 } }
                    }
                }
            })
        });
        var geocoder = Create(handler);

        var result = await geocoder.GeocodeAsync("412 Elm St, Cincinnati, OH 45220");

        Assert.AreEqual(GeocodeStatus.Found, result.Status);
        Assert.AreEqual("412 ELM ST, CINCINNATI, OH 45220", result.MatchedAddress);
        Assert.AreEqual(-84.5, result.Longitude);
        Assert.AreEqual(39.1, result.Latitude);
    }

    [TestMethod]
    public async Task EmptyMatchesReturnNotFound()
    {
        var geocoder = Create(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { result = new { addressMatches = Array.Empty<object>() } })
        }));

        var result = await geocoder.GeocodeAsync("unknown");

        Assert.AreEqual(GeocodeStatus.NotFound, result.Status);
    }

    [TestMethod]
    public async Task NonSuccessResponsesReturnUnavailable()
    {
        var geocoder = Create(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        var result = await geocoder.GeocodeAsync("unknown");

        Assert.AreEqual(GeocodeStatus.Unavailable, result.Status);
    }

    [TestMethod]
    public async Task TimeoutReturnsUnavailableWithoutLoggingAddress()
    {
        using var loggerFactory = new CapturingLoggerFactory();
        var geocoder = new CensusAddressGeocoder(
            new HttpClient(new DelayingHandler()) { Timeout = TimeSpan.FromMilliseconds(20) },
            Options.Create(new GeocoderOptions { BaseUrl = "https://example.test/geocoder", TimeoutSeconds = 1 }),
            loggerFactory.CreateLogger<CensusAddressGeocoder>());

        var result = await geocoder.GeocodeAsync("PRIVATE-ADDRESS-TEST");

        Assert.AreEqual(GeocodeStatus.Unavailable, result.Status);
        Assert.IsFalse(loggerFactory.Messages.Any(message => message.Contains("PRIVATE-ADDRESS-TEST", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task RequestAndMatchedAddressAreNeverLogged()
    {
        using var loggerFactory = new CapturingLoggerFactory();
        var address = "PRIVATE-ADDRESS-TEST";
        var geocoder = new CensusAddressGeocoder(
            new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { result = new { addressMatches = new[] { new { matchedAddress = "PRIVATE-MATCH", coordinates = new { x = -84.5, y = 39.1 } } } } })
            })),
            Options.Create(new GeocoderOptions { BaseUrl = "https://example.test/geocoder", TimeoutSeconds = 1 }),
            loggerFactory.CreateLogger<CensusAddressGeocoder>());

        await geocoder.GeocodeAsync(address);

        Assert.IsFalse(loggerFactory.Messages.Any(message => message.Contains(address, StringComparison.Ordinal) || message.Contains("PRIVATE-MATCH", StringComparison.Ordinal)));
    }

    private static CensusAddressGeocoder Create(HttpMessageHandler handler) => new(
        new HttpClient(handler),
        Options.Create(new GeocoderOptions { BaseUrl = "https://example.test/geocoder", TimeoutSeconds = 1 }),
        NullLogger<CensusAddressGeocoder>.Instance);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }

    private sealed class DelayingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class CapturingLoggerFactory : ILoggerFactory
    {
        public List<string> Messages { get; } = [];
        public void AddProvider(ILoggerProvider provider) { }
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(Messages);
        public void Dispose() { }
    }

    private sealed class CapturingLogger(List<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => messages.Add(formatter(state, exception));
    }
}
