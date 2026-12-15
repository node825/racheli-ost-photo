using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RacheliOstPhoto.Infrastructure.Time;

namespace RacheliOstPhoto.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> create the context without starting the web host, for example when adding a migration.
/// The connection string only needs a valid SQLite path; the tool never writes to it when scaffolding.
/// </summary>
public sealed class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;

        return new AppDbContext(options, new SystemClock());
    }
}
