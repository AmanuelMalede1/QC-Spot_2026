using Microsoft.EntityFrameworkCore;
using QC_Spot.Data;
using QC_Spot.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSingleton<SeededHomeGameCatalog>();
builder.Services.AddSingleton<IHomeGameCatalog>(services => services.GetRequiredService<SeededHomeGameCatalog>());
builder.Services.AddSingleton<IWeatherForecastProvider>(services => services.GetRequiredService<SeededHomeGameCatalog>());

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

app.Run();
