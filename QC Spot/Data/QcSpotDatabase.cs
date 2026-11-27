using Microsoft.Data.SqlClient;

namespace QC_Spot.Data;

public static class QcSpotDatabase
{
    // Azure SQL's free serverless tier pauses when idle and can take up to a minute to wake up,
    // so give the first connection more time than the 15-second default.
    private const int MinimumConnectTimeoutSeconds = 60;

    // "ConnectionStrings:QcSpot" (appsettings, user secrets, or App Service connection strings) wins;
    // otherwise use the AZURE_SQL_CONNECTIONSTRING setting that Azure Service Connector adds.
    // Returns null when neither is set, and the app falls back to the in-memory store.
    public static string? GetConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("QcSpot");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = configuration["AZURE_SQL_CONNECTIONSTRING"];
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        var builder = new SqlConnectionStringBuilder(connectionString);
        if (builder.ConnectTimeout < MinimumConnectTimeoutSeconds)
        {
            builder.ConnectTimeout = MinimumConnectTimeoutSeconds;
        }

        return builder.ConnectionString;
    }
}
