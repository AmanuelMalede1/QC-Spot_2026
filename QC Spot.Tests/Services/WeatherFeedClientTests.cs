using System.Net;
using System.Text.Json;
using QC_Spot.Services;

namespace QC_Spot.Tests.Services;

[TestClass]
public sealed class WeatherFeedClientTests
{
    private static readonly DateTimeOffset Hour = new(2027, 5, 1, 22, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task SendsConfiguredUserAgentOnEveryAttempt()
    {
        var handler = new ScriptedWeatherHandler(
            WeatherTestData.Status(HttpStatusCode.InternalServerError),
            WeatherTestData.Json(WeatherTestData.Forecast(WeatherTestData.Period(Hour))));

        var periods = await WeatherTestData.Client(handler).GetHourlyForecastAsync(CancellationToken.None);

        Assert.IsNotNull(periods);
        Assert.AreEqual(2, handler.Calls);
        Assert.IsTrue(handler.UserAgents.All(agent => agent == WeatherTestData.UserAgent));
    }

    [TestMethod]
    public async Task MissingContactSendsNoRequest()
    {
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Forecast()));

        var periods = await WeatherTestData.Client(handler, WeatherTestData.Options(contact: " ")).GetHourlyForecastAsync(CancellationToken.None);

        Assert.IsNull(periods);
        Assert.AreEqual(0, handler.Calls);
    }

    [TestMethod]
    public async Task DefaultSettingsHaveNoContactSoNoRequestIsSent()
    {
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json(WeatherTestData.Forecast()));
        var defaults = new WeatherOptions { Endpoint = "https://weather.example.test/hourly" };

        Assert.AreEqual(string.Empty, defaults.Contact);
        Assert.IsNull(await WeatherTestData.Client(handler, defaults).GetHourlyForecastAsync(CancellationToken.None));
        Assert.AreEqual(0, handler.Calls);
    }

    [TestMethod]
    public void RetryWaitsTheConfiguredPauseOrRetryAfterCappedAtThirtySeconds()
    {
        var settings = new WeatherOptions { RetryDelaySeconds = 2 };

        Assert.AreEqual(TimeSpan.FromSeconds(2), WeatherFeedClient.RetryDelay(settings, null));
        Assert.AreEqual(TimeSpan.FromSeconds(5), WeatherFeedClient.RetryDelay(settings, TimeSpan.FromSeconds(5)));
        Assert.AreEqual(TimeSpan.FromSeconds(30), WeatherFeedClient.RetryDelay(settings, TimeSpan.FromMinutes(5)));
    }

    [TestMethod]
    public async Task RetryHonorsRetryAfterFromTooManyRequests()
    {
        var handler = new ScriptedWeatherHandler(
            () =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(300));
                return response;
            },
            WeatherTestData.Json(WeatherTestData.Forecast(WeatherTestData.Period(Hour))));
        var watch = System.Diagnostics.Stopwatch.StartNew();

        var periods = await WeatherTestData.Client(handler).GetHourlyForecastAsync(CancellationToken.None);

        Assert.IsNotNull(periods);
        Assert.AreEqual(2, handler.Calls);
        Assert.IsTrue(watch.Elapsed >= TimeSpan.FromMilliseconds(250), $"retried after {watch.Elapsed}");
    }

    [TestMethod]
    public async Task NonTransientStatusIsNotRetried()
    {
        var handler = new ScriptedWeatherHandler(WeatherTestData.Status(HttpStatusCode.NotFound));

        Assert.IsNull(await WeatherTestData.Client(handler).GetHourlyForecastAsync(CancellationToken.None));
        Assert.AreEqual(1, handler.Calls);
    }

    [TestMethod]
    public async Task NetworkFailureIsRetriedExactlyOnce()
    {
        var handler = new ScriptedWeatherHandler(() => throw new HttpRequestException("dns"));

        Assert.IsNull(await WeatherTestData.Client(handler).GetHourlyForecastAsync(CancellationToken.None));
        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task InvalidSchemaFailsAfterOneRetry()
    {
        var handler = new ScriptedWeatherHandler(WeatherTestData.Json("{\"properties\":{}}"));

        Assert.IsNull(await WeatherTestData.Client(handler).GetHourlyForecastAsync(CancellationToken.None));
        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task TimeoutIsRetriedOnceThenFails()
    {
        var handler = new SlowWeatherHandler();

        var result = await WeatherTestData.Client(handler, timeout: TimeSpan.FromMilliseconds(50)).GetHourlyForecastAsync(CancellationToken.None);

        Assert.IsNull(result);
        Assert.AreEqual(2, handler.Calls);
    }

    [TestMethod]
    public async Task CancellationStopsWithoutRetry()
    {
        var handler = new SlowWeatherHandler();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<OperationCanceledException>(() => WeatherTestData.Client(handler).GetHourlyForecastAsync(cancellation.Token));
        Assert.AreEqual(1, handler.Calls);
    }

    [TestMethod]
    public void MalformedPeriodsAreSkippedWithoutFailingTheResponse()
    {
        var json = WeatherTestData.Forecast(
            WeatherTestData.Period(Hour),
            WeatherTestData.Period(Hour.AddHours(1), precipitation: null),
            WeatherTestData.Period(Hour.AddHours(2), shortForecast: null),
            WeatherTestData.Period(Hour.AddHours(3), end: Hour.AddHours(3)));
        using var document = JsonDocument.Parse(json);

        var periods = WeatherFeedClient.ParsePeriods(document.RootElement, out var skipped);

        Assert.AreEqual(1, periods.Count);
        Assert.AreEqual(3, skipped);
        Assert.AreEqual("F", periods[0].TemperatureUnit);
    }

    private sealed class SlowWeatherHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}

[TestClass]
public sealed class WeatherForecastMatcherTests
{
    private static readonly DateTimeOffset Hour = new(2027, 5, 1, 22, 0, 0, TimeSpan.Zero);

    private static HourlyForecastPeriod P(DateTimeOffset start, string label) => new(start, start.AddHours(1), 70, "F", 10, label);

    [TestMethod]
    public void StartBoundaryIsInclusiveAndEndBoundaryIsExclusive()
    {
        var periods = new[] { P(Hour, "first"), P(Hour.AddHours(1), "second") };

        Assert.AreEqual("first", WeatherForecastMatcher.Match(periods, Hour)!.ShortForecast);
        Assert.AreEqual("second", WeatherForecastMatcher.Match(periods, Hour.AddHours(1))!.ShortForecast);
        Assert.IsNull(WeatherForecastMatcher.Match(periods, Hour.AddHours(2)));
    }

    [TestMethod]
    public void OffsetsAreComparedAsUtcInstants()
    {
        var periods = new[] { P(Hour, "first") };
        var easternStart = new DateTimeOffset(2027, 5, 1, 18, 10, 0, TimeSpan.FromHours(-4)); // 22:10 UTC

        Assert.AreEqual("first", WeatherForecastMatcher.Match(periods, easternStart)!.ShortForecast);
    }

    [TestMethod]
    public void DuplicatePeriodsUseTheFirstInProviderOrder()
    {
        var periods = new[] { P(Hour, "first"), P(Hour, "duplicate") };

        Assert.AreEqual("first", WeatherForecastMatcher.Match(periods, Hour.AddMinutes(30))!.ShortForecast);
    }

    [TestMethod]
    public void PrecipitationThresholdIsMoreThanTwenty()
    {
        Assert.AreEqual(WeatherProvider.NoRainMessage, WeatherForecastMatcher.PrecipitationGuidance(20));
        Assert.AreEqual(WeatherProvider.RainGearMessage, WeatherForecastMatcher.PrecipitationGuidance(21));
    }
}
