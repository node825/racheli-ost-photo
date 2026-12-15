using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Infrastructure;

namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// Composes the tool's host out of the real Infrastructure registrations, so the import uses exactly the processor,
/// storage and database context the API uses. Configuration is built in memory from the command line instead of
/// appsettings files: the tool must not depend on the API's working directory or its Development settings.
/// </summary>
public static class ImportHost
{
    public static IHost Create(ImportArguments arguments, IEnumerable<KeyValuePair<string, string?>>? overrides = null)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        // An empty builder: no appsettings.json, no environment variables, no command-line configuration.
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "RacheliOstPhoto.MediaImport",
            DisableDefaults = true,
        });

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ConnectionStrings:Default"] = arguments.ConnectionString,
            ["Media:RootPath"] = arguments.MediaRoot,
            ["Seed:Enabled"] = "false",
            // AddInfrastructure validates JwtOptions when the host starts (Secret of at least 32 characters) even
            // though this tool never issues a token, so a fixed placeholder satisfies the validator. It is not a secret.
            ["Jwt:Secret"] = "media-import-tool-issues-no-tokens-placeholder-secret",
        });

        if (overrides is not null)
        {
            // Later sources win, so tests can switch the seed on or point at another folder.
            builder.Configuration.AddInMemoryCollection(overrides);
        }

        builder.Logging.AddSimpleConsole(options =>
        {
            options.SingleLine = true;
            options.TimestampFormat = "HH:mm:ss ";
        });
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);

        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddScoped<ImportService>();

        return builder.Build();
    }
}
