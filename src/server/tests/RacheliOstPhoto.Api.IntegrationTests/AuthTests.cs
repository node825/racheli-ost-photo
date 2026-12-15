using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// Login, lockout and the protected auth endpoints. POST /auth/login is rate limited to 10 per minute per IP and
/// every test request shares one partition, so this class makes few login calls and the factory caches its token.
/// </summary>
[Collection(SharedApi.Name)]
public class AuthTests(ApiFactory factory)
{
    private static readonly Uri LoginUri = new("/api/v1/auth/login", UriKind.Relative);
    private static readonly Uri LogoutUri = new("/api/v1/auth/logout", UriKind.Relative);
    private static readonly Uri MeUri = new("/api/v1/auth/me", UriKind.Relative);

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenAndFutureExpiry()
    {
        using var client = factory.CreateClient();
        var body = new { email = factory.AdminEmail, password = ApiFactory.AdminPassword };

        using var response = await client.PostAsJsonAsync(LoginUri, body, CancellationToken.None);
        var login = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, login.Str("accessToken").Split('.').Length); // header.payload.signature
        var expiresAt = login["expiresAt"]!.GetValue<DateTime>().ToUniversalTime();
        Assert.InRange(expiresAt, DateTime.UtcNow.AddHours(7), DateTime.UtcNow.AddHours(9));
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401InvalidCredentials()
    {
        using var client = factory.CreateClient();
        var body = new { email = factory.AdminEmail, password = "definitely-not-the-password" };

        using var response = await client.PostAsJsonAsync(LoginUri, body, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("auth.invalid_credentials", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsTheSame401Code()
    {
        using var client = factory.CreateClient();
        var body = new { email = "nobody@example.com", password = ApiFactory.AdminPassword };

        using var response = await client.PostAsJsonAsync(LoginUri, body, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("auth.invalid_credentials", problem.Str("errorCode"));
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401ProblemDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(MeUri, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("auth.unauthorized", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
        Assert.Contains(response.Headers.WwwAuthenticate, challenge => challenge.Scheme == "Bearer");
    }

    [Fact]
    public async Task Me_WithToken_ReturnsTheSeedAdmin()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(MeUri, CancellationToken.None);
        var admin = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(factory.AdminEmail, admin.Str("email"));
        Assert.NotNull(admin["lastLoginAt"]);
    }

    [Fact]
    public async Task Logout_WithToken_Returns204()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PostAsync(LogoutUri, content: null, CancellationToken.None);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Login_FifthFailure_Returns423_AndTheRightPasswordIsRefusedWhileLocked()
    {
        // Four failures are registered on the entity directly, so the HTTP part needs only two login calls.
        await UpdateAdminAsync(admin =>
        {
            admin.RegisterSuccessfulLogin(DateTime.UtcNow);

            for (var attempt = 0; attempt < AdminUser.MaxFailedLoginAttempts - 1; attempt++)
            {
                admin.RegisterFailedLogin(DateTime.UtcNow);
            }
        });

        try
        {
            using var client = factory.CreateClient();
            var wrong = new { email = factory.AdminEmail, password = "wrong-once-more" };
            var right = new { email = factory.AdminEmail, password = ApiFactory.AdminPassword };

            using var fifth = await client.PostAsJsonAsync(LoginUri, wrong, CancellationToken.None);
            var fifthProblem = await JsonAssert.ReadAsync(fifth);

            Assert.Equal(HttpStatusCode.Locked, fifth.StatusCode);
            Assert.Equal("auth.locked", fifthProblem.Str("errorCode"));

            // The lockout says when it ends: fifteen minutes at most, in the body and in Retry-After.
            var retryAfterSeconds = fifthProblem["retryAfterSeconds"]!.GetValue<int>();
            Assert.InRange(retryAfterSeconds, 1, (int)AdminUser.LockoutDuration.TotalSeconds);
            Assert.Equal(TimeSpan.FromSeconds(retryAfterSeconds), fifth.Headers.RetryAfter?.Delta);
            var lockedUntil = DateTime.Parse(fifthProblem.Str("lockedUntil"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            Assert.InRange(lockedUntil, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));

            using var whileLocked = await client.PostAsJsonAsync(LoginUri, right, CancellationToken.None);
            var lockedProblem = await JsonAssert.ReadAsync(whileLocked);

            Assert.Equal(HttpStatusCode.Locked, whileLocked.StatusCode);
            Assert.Equal("auth.locked", lockedProblem.Str("errorCode"));
        }
        finally
        {
            // The host and database are shared by every test class: put the admin back.
            await UpdateAdminAsync(admin => admin.RegisterSuccessfulLogin(DateTime.UtcNow));
        }
    }

    /// <summary>Loads the seed admin through the real repository, applies the change and saves it, like a command would.</summary>
    private async Task UpdateAdminAsync(Action<AdminUser> change)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var admins = scope.ServiceProvider.GetRequiredService<IAdminUserRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var admin = await admins.GetByEmailAsync(factory.AdminEmail, CancellationToken.None)
            ?? throw new InvalidOperationException("The seed admin is missing.");

        change(admin);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }
}
