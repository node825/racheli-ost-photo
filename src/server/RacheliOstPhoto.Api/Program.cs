using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using RacheliOstPhoto.Api.Endpoints;
using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Health;
using RacheliOstPhoto.Api.Logging;
using RacheliOstPhoto.Api.Middleware;
using RacheliOstPhoto.Api.Options;
using RacheliOstPhoto.Api.RateLimiting;
using RacheliOstPhoto.Api.Security;
using RacheliOstPhoto.Application;
using RacheliOstPhoto.Infrastructure;
using RacheliOstPhoto.Infrastructure.Media;
using RacheliOstPhoto.Infrastructure.Options;
using RacheliOstPhoto.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;

// A bootstrap logger catches failures before the host and its configuration exist.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Wiring mistakes fail at startup in every environment, not only in Development.
    builder.Host.UseDefaultServiceProvider(options =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });

    // Sinks, levels and retention come from the "Serilog" section: console plus a daily compact-JSON file in logs/.
    builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Destructure.With<SensitiveDataDestructuringPolicy>());

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    builder.Services.AddOptions<CorsOptions>()
        .BindConfiguration(CorsOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    // Enums travel as their names (e.g. "Before", "He") and numbers only as numbers, so the OpenAPI document
    // (and the client types generated from it) stays precise: `integer`, not `integer | string`.
    builder.Services.ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });

    // Errors: ProblemDetails everywhere, with errorCode and traceId.
    builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiProblems.Customize);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // In Production the API sits behind a reverse proxy on the same machine (deploy/Caddyfile). Trust its
    // X-Forwarded-For and X-Forwarded-Proto so rate limiting and logs see the visitor's address, not 127.0.0.1.
    // Only loopback proxies are trusted (the framework default), so a client cannot spoof its address.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

    builder.Services.AddApiRateLimiting();
    builder.Services.AddApiAuthentication();

    var allowedOrigins = builder.Configuration.GetSection($"{CorsOptions.SectionName}:{nameof(CorsOptions.AllowedOrigins)}").Get<string[]>() ?? [];
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)));

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database")
        .AddCheck<MediaFolderHealthCheck>("media-folder");

    builder.Services.AddOpenApi("v1");

    var app = builder.Build();

    // Order matters: the forwarded client address first, then the correlation id before anything logs or fails.
    app.UseForwardedHeaders();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseMiddleware<ClientAbortMiddleware>(); // inside the request log, so an aborted request is logged as 499
    app.UseCors();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthEndpoints();
    app.MapApiEndpoints();

    var isTesting = app.Environment.IsEnvironment("Testing");

    if (app.Environment.IsDevelopment() || isTesting)
    {
        app.MapDevEndpoints();
    }

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi(); // /openapi/v1.json drives `npm run gen:api`
        app.MapScalarApiReference(options => options.WithTitle("RacheliOstPhoto API")); // /scalar/v1
    }

    // The media folder must exist before the first health probe or upload.
    MediaPaths.EnsureRoot(app.Services.GetRequiredService<IOptions<MediaOptions>>().Value);

    // Development and tests apply migrations and seed on start; Production runs `dotnet ef database update` explicitly.
    await app.Services.InitializeDatabaseAsync(
        applyMigrations: app.Environment.IsDevelopment() || isTesting,
        app.Lifetime.ApplicationStopping);

    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var urls = string.Join(", ", app.Urls);
        Log.Information("RacheliOstPhoto API is listening on {Urls}", urls);
        Log.Information("Health page: {HealthUrl}", app.Urls.Select(url => url + "/health/ui").FirstOrDefault());

        if (app.Environment.IsDevelopment())
        {
            Log.Information("API reference: {ScalarUrl}", app.Urls.Select(url => url + "/scalar/v1").FirstOrDefault());
        }

        var seed = app.Services.GetRequiredService<IOptions<SeedOptions>>().Value;
        if (seed.Enabled)
        {
            Log.Information("Admin login: {AdminEmail} (password: Seed:AdminPassword in appsettings.Development.json)", seed.AdminEmail);
        }
    });

    await app.RunAsync();
    return 0;
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "Host terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Makes the entry point visible to the integration tests' WebApplicationFactory.</summary>
public partial class Program
{
}
