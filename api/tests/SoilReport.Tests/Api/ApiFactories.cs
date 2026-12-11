using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SoilReport.Infrastructure;

namespace SoilReport.Tests.Api;

/// <summary>Gives every request the same loopback client address, as Kestrel would.</summary>
internal sealed class FixedRemoteIpStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            return nextMiddleware(context);
        });
        next(app);
    };
}

/// <summary>For endpoints that never touch the database (calculate, validation, health). The connection string is never opened.</summary>
public sealed class CalculateOnlyFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SoilReport", "Server=never-connected;Database=none");
        // Pins "no key": an ANTHROPIC_API_KEY in the developer's environment must not leak into the tests.
        builder.UseSetting("Anthropic:ApiKey", "");
        // TestServer has no socket, so no remote IP; the explain rate limiter partitions by it.
        builder.ConfigureServices(s => s.AddTransient<IStartupFilter, FixedRemoteIpStartupFilter>());
    }
}

/// <summary>
/// Runs the real API against a real SQL Server. TEST_SQL_CONNECTION must point at a server (CI: a service container;
/// locally: see the README). Each fixture gets its own database, created by applying the checked-in migrations.
/// </summary>
public sealed class SqlApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString;

    public SqlApiFactory()
    {
        var server = Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException(
                "TEST_SQL_CONNECTION is not set. Integration tests need a SQL Server; run them with a database or exclude them with --filter \"Category!=Integration\".");
        _connectionString = new SqlConnectionStringBuilder(server) { InitialCatalog = $"SoilReportTest_{Guid.NewGuid():N}" }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:SoilReport", _connectionString);

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SoilReportDbContext>().Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        using (var scope = Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<SoilReportDbContext>().Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }
}
