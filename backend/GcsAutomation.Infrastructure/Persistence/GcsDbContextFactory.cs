namespace GcsAutomation.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>
/// Enables 'dotnet ef migrations' offline design-time generation without embedding production credentials.
/// </summary>
public sealed class GcsDbContextFactory : IDesignTimeDbContextFactory<GcsDbContext>
{
    public GcsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("GCS_DESIGNTIME_CONNECTION_STRING")
            ?? "Server=localhost;Database=GcsAutomationDesignTime;Trusted_Connection=True;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<GcsDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(GcsDbContext).Assembly.FullName));

        return new GcsDbContext(optionsBuilder.Options);
    }
}
