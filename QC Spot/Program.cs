using Microsoft.EntityFrameworkCore;
using QC_Spot.Data;
using QC_Spot.Models;
using QC_Spot.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.Configure<WeatherOptions>(builder.Configuration.GetSection("Weather"));
builder.Services.Configure<NeighborhoodInsightsOptions>(builder.Configuration.GetSection(NeighborhoodInsightsOptions.SectionName));
builder.Services.Configure<GeocoderOptions>(builder.Configuration.GetSection("Geocoder"));

// The schedule and weather clients live inside singletons, so each keeps one handler for the app's
// lifetime. Recycling pooled connections every 15 minutes lets DNS changes for the providers be
// picked up anyway (the usual IHttpClientFactory pitfall).
static SocketsHttpHandler RecyclingHandler() => new() { PooledConnectionLifetime = TimeSpan.FromMinutes(15) };

// The User-Agent is added per request by WeatherFeedClient so it is on every attempt (FR-002).
builder.Services.AddHttpClient<WeatherFeedClient>((services, client) =>
{
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<WeatherOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
}).ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddHttpClient<NeighborhoodInsightsClient>((services, client) =>
{
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<NeighborhoodInsightsOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = options.Timeout;
}).ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddSingleton<INeighborhoodInsightsClient>(services => services.GetRequiredService<NeighborhoodInsightsClient>());
builder.Services.AddSingleton<NeighborhoodInsightsSnapshotStore>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<NeighborhoodInsightsCatalog>();
builder.Services.AddHostedService<NeighborhoodInsightsRefreshWorker>();

builder.Services.AddHttpClient<IAddressGeocoder, CensusAddressGeocoder>((services, client) =>
{
    // FR-007: 4 seconds by default (appsettings), configurable; only a zero or negative value is raised to 1.
    // CensusAddressGeocoder builds the full request URL from GeocoderOptions.BaseUrl, so no BaseAddress is set.
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<GeocoderOptions>>().Value;
    client.Timeout = GeocoderOptions.RequestTimeout(options);
}).ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddSingleton<SeededHomeGameCatalog>();
builder.Services.AddHttpClient<MlbRedsScheduleClient>(client => client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddHttpClient("espn-bengals", client =>
{
    client.BaseAddress = new Uri("https://site.api.espn.com/apis/site/v2/sports/football/nfl/teams/cin/schedule");
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddHttpClient("espn-fc-cincinnati", client =>
{
    client.BaseAddress = new Uri("https://site.api.espn.com/apis/site/v2/sports/soccer/usa.1/teams/18267/schedule");
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(RecyclingHandler);
builder.Services.AddSingleton<IScheduleProviderClient>(services => services.GetRequiredService<MlbRedsScheduleClient>());
builder.Services.AddSingleton<IScheduleProviderClient>(services =>
{
    var factory = services.GetRequiredService<IHttpClientFactory>();
    return new EspnScheduleClient(factory.CreateClient("espn-bengals"), ScheduleProviders.Bengals, Team.Bengals, services.GetRequiredService<ILogger<EspnScheduleClient>>());
});
builder.Services.AddSingleton<IScheduleProviderClient>(services =>
{
    var factory = services.GetRequiredService<IHttpClientFactory>();
    return new EspnScheduleClient(factory.CreateClient("espn-fc-cincinnati"), ScheduleProviders.FcCincinnati, Team.FcCincinnati, services.GetRequiredService<ILogger<EspnScheduleClient>>());
});
builder.Services.AddSingleton<ScheduleHomeGameCatalog>();
builder.Services.AddSingleton<IHomeGameCatalog>(services => services.GetRequiredService<ScheduleHomeGameCatalog>());
builder.Services.AddSingleton<WeatherForecastCatalog>();
builder.Services.AddSingleton<IWeatherForecastProvider>(services => services.GetRequiredService<WeatherForecastCatalog>());
builder.Services.AddHostedService<HomeGameRefreshWorker>();
builder.Services.AddHostedService<WeatherRefreshWorker>();

// Use Azure SQL when a connection string is configured; otherwise keep the in-memory store
// (local runs, tests, and the test deployment).
var sqlConnectionString = QcSpotDatabase.GetConnectionString(builder.Configuration);
if (sqlConnectionString is null)
{
    builder.Services.AddSingleton<IQcSpotStore, InMemoryQcSpotStore>();
}
else
{
    builder.Services.AddDbContextFactory<QcSpotDbContext>(options =>
        options.UseSqlServer(sqlConnectionString, sql => sql.EnableRetryOnFailure()));
    builder.Services.AddSingleton<IQcSpotStore, SqlQcSpotStore>();
}

builder.Services.AddSingleton<IQcSpotMarketplace, QcSpotMarketplace>();

var app = builder.Build();

if (sqlConnectionString is null)
{
    app.Logger.LogInformation("No database connection string found; using the in-memory store.");
}
else
{
    // Apply any pending EF Core migrations (creates the tables on first start, updates them later).
    // The app's managed identity has CONTROL on the database. The context is disposed right after.
    try
    {
        using (var db = app.Services.GetRequiredService<IDbContextFactory<QcSpotDbContext>>().CreateDbContext())
        {
            db.Database.Migrate();
        }
        app.Logger.LogInformation("Using the SQL database store.");
    }
    catch (Exception ex)
    {
        app.Logger.LogCritical(ex, "Could not reach or update the SQL database. Check the connection string, the server firewall, and the app's managed identity access.");
        throw;
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapGet("/neighborhood-insights.json", (NeighborhoodInsightsCatalog catalog) =>
{
    var current = catalog.Current;
    var response = new NeighborhoodInsightsJsonResponse(
        current.UpdatedAtUtc,
        current.IsStale,
        current.Items.Select(item => new NeighborhoodInsightsJsonItem(
            item.Neighborhood,
            item.BusinessType,
            item.ReportedCrimes,
            item.BuildingPermits,
            item.SafetyScore,
            item.GrowthScore,
            item.OverallScore,
            item.SavedAtUtc.ToUniversalTime().ToString("O"))).ToArray());
    return Results.Json(response);
});

app.Run();
