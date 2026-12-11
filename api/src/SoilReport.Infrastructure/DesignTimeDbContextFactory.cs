using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SoilReport.Infrastructure;

/// <summary>
/// Used only by `dotnet ef` to build the model when adding a migration or building the migration bundle.
/// The connection below is a model-building placeholder, never used to connect: the bundle takes the real
/// connection with <c>--connection</c> at apply time. The API itself never migrates.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SoilReportDbContext>
{
    public SoilReportDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SoilReportDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("SOILREPORT_SQL_CONNECTION") ?? "Server=design-time-placeholder;Database=SoilReport")
            .Options);
}
