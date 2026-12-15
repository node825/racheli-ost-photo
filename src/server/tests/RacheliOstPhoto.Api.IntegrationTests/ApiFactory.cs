using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using RacheliOstPhoto.Infrastructure.Options;
using RacheliOstPhoto.Infrastructure.Persistence;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// Boots the real API in the "Testing" environment against an in-memory SQLite database that lives as long as the
/// open connection. The real seed files are loaded, so tests see the same data as a fresh development run.
/// The media root points at a temporary folder; nothing touches app.db or media/.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The seed admin password handed to the host below. Tests log in with it, never with the Development one.</summary>
    public const string AdminPassword = "Integration-Tests-Pass-1!";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly string _mediaRoot = Path.Combine(Path.GetTempPath(), "racheli-ost-photo-tests", Guid.NewGuid().ToString("N"));
    private readonly Lazy<Task<string>> _adminToken;

    public ApiFactory()
    {
        _adminToken = new Lazy<Task<string>>(LoginAsAdminAsync, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>The seed admin's email, read from the same options the seeder uses.</summary>
    public string AdminEmail => Services.GetRequiredService<IOptions<SeedOptions>>().Value.AdminEmail;

    /// <summary>The temporary media folder this host writes to, so tests can check what lands on disk.</summary>
    public string MediaRoot => _mediaRoot;

    /// <summary>
    /// Logs in once and caches the token for the lifetime of the factory. Login is rate limited to 10 per minute per
    /// IP and every test request shares one partition, so tests of protected endpoints must not log in on their own.
    /// </summary>
    public Task<string> AdminTokenAsync() => _adminToken.Value;

    /// <summary>A client that already carries the admin bearer token, for every protected endpoint test.</summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await AdminTokenAsync());
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Secret", "integration-tests-secret-with-at-least-32-characters");
        builder.UseSetting("Seed:Enabled", "true");
        builder.UseSetting("Seed:Folder", LocateSeedFolder());
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Media:RootPath", _mediaRoot);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            _connection.Open();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();

            try
            {
                if (Directory.Exists(_mediaRoot))
                {
                    Directory.Delete(_mediaRoot, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best effort: a leftover temp folder is harmless.
            }
        }

        base.Dispose(disposing);
    }

    private async Task<string> LoginAsAdminAsync()
    {
        using var client = CreateClient();
        var body = new { email = AdminEmail, password = AdminPassword };

        using var response = await client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), body, CancellationToken.None);

        if (!response.IsSuccessStatusCode)
        {
            var text = await response.Content.ReadAsStringAsync(CancellationToken.None);
            throw new InvalidOperationException($"Admin login for the tests failed with {response.StatusCode}: {text}");
        }

        return (await JsonAssert.ReadAsync(response)).Str("accessToken");
    }

    /// <summary>Walks up from the test binaries to the repository root and returns its seed folder.</summary>
    private static string LocateSeedFolder()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "seed");

            if (File.Exists(Path.Combine(candidate, "categories.json")))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"No seed folder found above {AppContext.BaseDirectory}.");
    }
}
