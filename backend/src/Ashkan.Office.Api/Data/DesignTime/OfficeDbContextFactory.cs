using Ashkan.Office.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ashkan.Office.Api.Data;

/// <summary>
/// Creates the SQLite DbContext for EF Core tooling without starting the web host,
/// running EnsureCreated, or executing demo seed logic.
/// </summary>
public sealed class OfficeDbContextFactory : IDesignTimeDbContextFactory<OfficeDbContext>
{
    public OfficeDbContext CreateDbContext(string[] args)
    {
        var contentRoot = FindContentRoot();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(contentRoot)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("OfficeDb");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:OfficeDb is missing.");

        var options = new DbContextOptionsBuilder<OfficeDbContext>()
            .UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly(typeof(OfficeDbContext).Assembly.FullName))
            .Options;

        return new OfficeDbContext(options);
    }

    private static string FindContentRoot()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "appsettings.json")) &&
                File.Exists(Path.Combine(current.FullName, "Ashkan.Office.Api.csproj")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate Ashkan.Office.Api project root. Run dotnet ef from the API project directory.");
    }
}
