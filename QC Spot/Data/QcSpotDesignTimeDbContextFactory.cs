using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace QC_Spot.Data;

// Used only by the dotnet-ef tool ("dotnet ef migrations add ...") to build SQL Server migrations.
// It never connects, so the placeholder connection string is never used at runtime.
public sealed class QcSpotDesignTimeDbContextFactory : IDesignTimeDbContextFactory<QcSpotDbContext>
{
    public QcSpotDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<QcSpotDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=QcSpotDesignTime;Trusted_Connection=True")
            .Options);
}
