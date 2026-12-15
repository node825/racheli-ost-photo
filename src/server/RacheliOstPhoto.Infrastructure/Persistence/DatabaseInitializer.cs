using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Infrastructure.Seeding;

namespace RacheliOstPhoto.Infrastructure.Persistence;

/// <summary>Startup database work: migrations (Development only, by policy) and seeding (when enabled).</summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Applies pending migrations when <paramref name="applyMigrations"/> is true; otherwise only warns about them,
    /// because Production runs <c>dotnet ef database update</c> as an explicit step. Then seeds.
    /// </summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        bool applyMigrations,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

        if (applyMigrations)
        {
            if (pending.Count > 0)
            {
                logger.LogInformation("Applying {Count} pending migration(s) to {Database}", pending.Count, context.Database.GetDbConnection().DataSource);
                await context.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                logger.LogInformation("Database schema is up to date");
            }
        }
        else if (pending.Count > 0)
        {
            logger.LogWarning("The database has {Count} pending migration(s); run `dotnet ef database update`", pending.Count);
        }

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync(cancellationToken);
    }
}
