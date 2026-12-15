using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>The site settings tab: one row, read in full and replaced in full. The seed values are restored after every change.</summary>
[Collection(SharedApi.Name)]
public class AdminSiteSettingsEndpointsTests(ApiFactory factory)
{
    private static readonly Uri AdminUri = new("/api/v1/admin/site-settings", UriKind.Relative);
    private static readonly Uri PublicEnglishUri = new("/api/v1/site-settings?lang=en", UriKind.Relative);

    [Fact]
    public async Task Get_ReturnsTheSeedValuesInBothLanguages()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(AdminUri, CancellationToken.None);
        var settings = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Racheli Ostrov", settings.Str("photographerNameEn"));
        Assert.Equal("Children's photography in natural light", settings.Str("taglineEn"));
        Assert.Equal(settings.Str("photographerNameHe"), settings.Str("photographerName")); // Hebrew is the default language.
        Assert.Equal("053-4199158", settings.Str("phone"));
        Assert.Equal("racheli.ost.photo", settings.Str("instagram"));
        Assert.Empty(settings.Arr("heroPhotoIds"));
    }

    [Fact]
    public async Task Put_ChangesTheTagline_AndThePublicSiteShowsIt()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        using var original = await client.GetAsync(AdminUri, CancellationToken.None);
        var before = await JsonAssert.ReadAsync(original);

        try
        {
            using var response = await client.PutAsJsonAsync(AdminUri, BodyFrom(before, taglineEn: "Tagline changed by the integration test"), CancellationToken.None);
            var updated = await JsonAssert.ReadAsync(response);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Tagline changed by the integration test", updated.Str("taglineEn"));
            Assert.Equal(before.Str("taglineHe"), updated.Str("taglineHe"));

            using var publicResponse = await client.GetAsync(PublicEnglishUri, CancellationToken.None);
            var publicSettings = await JsonAssert.ReadAsync(publicResponse);

            Assert.Equal("Tagline changed by the integration test", publicSettings.Str("tagline"));
        }
        finally
        {
            using var restore = await client.PutAsJsonAsync(AdminUri, BodyFrom(before, before.Str("taglineEn")), CancellationToken.None);
            Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        }
    }

    [Fact]
    public async Task Put_InvalidPhone_Returns400WithTheFieldCode()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        using var original = await client.GetAsync(AdminUri, CancellationToken.None);
        var before = await JsonAssert.ReadAsync(original);

        using var response = await client.PutAsJsonAsync(AdminUri, BodyFrom(before, before.Str("taglineEn"), phone: "12345"), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.failed", problem.Str("errorCode"));
        var phoneErrors = problem["errors"]!["phone"]!.AsArray().Select(code => code!.GetValue<string>());
        Assert.Contains("settings.phone.invalid", phoneErrors);
    }

    /// <summary>The full PUT body built from a GET response, with the fields a test wants to change swapped in.</summary>
    private static object BodyFrom(JsonNode settings, string taglineEn, string? phone = null) => new
    {
        photographerNameHe = settings.Str("photographerNameHe"),
        photographerNameEn = settings.Str("photographerNameEn"),
        taglineHe = settings.Str("taglineHe"),
        taglineEn,
        aboutHe = settings.Str("aboutHe"),
        aboutEn = settings.Str("aboutEn"),
        phone = phone ?? settings.Str("phone"),
        whatsAppNumber = settings.Str("whatsAppNumber"),
        email = settings.Str("email"),
        instagram = settings.Str("instagram"),
        serviceAreaHe = settings.Str("serviceAreaHe"),
        serviceAreaEn = settings.Str("serviceAreaEn"),
        heroPhotoIds = settings.Arr("heroPhotoIds").Select(id => id!.GetValue<Guid>()).ToArray(),
    };
}
