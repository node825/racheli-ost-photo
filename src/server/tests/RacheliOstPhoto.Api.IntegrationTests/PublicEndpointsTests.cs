using System.Net;
using System.Net.Http.Json;

namespace RacheliOstPhoto.Api.IntegrationTests;

[Collection(SharedApi.Name)]
public class PublicEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Categories_DefaultLanguageIsHebrew_AndOnlyListedCategoriesAreReturned()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/categories", UriKind.Relative), CancellationToken.None);
        var categories = (await JsonAssert.ReadAsync(response)).AsArray();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(5, categories.Count);
        Assert.DoesNotContain(categories, category => category!.Str("slug") == "behind-the-scenes");
        Assert.All(categories, category => Assert.Equal(category!.Str("nameHe"), category.Str("name")));
        Assert.All(categories, category => Assert.Equal(0, category!.Int("publishedPhotoCount")));
    }

    [Fact]
    public async Task Categories_WithEnglishLang_ReturnsEnglishNames()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/categories?lang=en", UriKind.Relative), CancellationToken.None);
        var categories = (await JsonAssert.ReadAsync(response)).AsArray();

        var chalaka = Assert.Single(categories, category => category!.Str("slug") == "chalaka");
        Assert.Equal("Chalaka", chalaka!.Str("name"));
        Assert.Equal(chalaka.Str("nameEn"), chalaka.Str("name"));
    }

    [Fact]
    public async Task Categories_AcceptLanguageHeader_IsHonoured()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        using var response = await client.GetAsync(new Uri("/api/v1/categories/studio", UriKind.Relative), CancellationToken.None);
        var category = await JsonAssert.ReadAsync(response);

        Assert.Equal("Studio", category.Str("name"));
    }

    [Fact]
    public async Task CategoryBySlug_UnlistedButActive_IsReachable()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/categories/behind-the-scenes", UriKind.Relative), CancellationToken.None);
        var category = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(category.Bool("isActive"));
        Assert.False(category.Bool("isListed"));
    }

    [Fact]
    public async Task CategoryBySlug_Unknown_ReturnsProblemDetailsWithErrorCodeAndTraceId()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/categories/no-such-category", UriKind.Relative), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("category.not_found", problem.Str("errorCode"));
        Assert.Equal(404, problem.Int("status"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task Packages_ReturnsThreeWithFeatures_OutdoorHighlighted()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/packages?lang=en", UriKind.Relative), CancellationToken.None);
        var packages = (await JsonAssert.ReadAsync(response)).AsArray();

        Assert.Equal(3, packages.Count);
        var highlighted = Assert.Single(packages, package => package!.Bool("isHighlighted"));
        Assert.Equal("outdoor", highlighted.Str("slug"));
        Assert.Equal(750m, highlighted.Dec("priceIls"));
        Assert.Equal(4, highlighted.Arr("features").Count);
    }

    [Fact]
    public async Task Faq_ReturnsThreeSectionsInOrder()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/faq", UriKind.Relative), CancellationToken.None);
        var sections = (await JsonAssert.ReadAsync(response)).AsArray();

        Assert.Equal(["Before", "During", "After"], sections.Select(section => section!.Str("section")).ToArray());
        Assert.Equal(7, sections.Sum(section => section!.Arr("items").Count));
    }

    [Fact]
    public async Task Photos_NothingPublishedYet_ReturnsEmptyPage()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/photos?category=outdoor&pageSize=500", UriKind.Relative), CancellationToken.None);
        var page = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, page.Int("totalCount"));
        Assert.Empty(page.Arr("items"));
        Assert.Equal(100, page.Int("pageSize"));
    }

    [Fact]
    public async Task SiteSettings_ReturnsContactDetails_AndNoHeroPhotosYet()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/site-settings?lang=en", UriKind.Relative), CancellationToken.None);
        var settings = await JsonAssert.ReadAsync(response);

        Assert.Equal("Racheli Ostrov", settings.Str("photographerName"));
        Assert.Equal("053-4199158", settings.Str("phone"));
        Assert.Equal("972534199158", settings.Str("whatsAppNumber"));
        Assert.Empty(settings.Arr("heroPhotos"));
    }

    [Fact]
    public async Task BookingRequest_InvalidPhone_Returns400WithFieldErrorCodes()
    {
        using var client = factory.CreateClient();
        var body = new { fullName = "Test Parent", phone = "12345", language = "He" };

        using var response = await client.PostAsJsonAsync(new Uri("/api/v1/booking-requests", UriKind.Relative), body, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.failed", problem.Str("errorCode"));
        var phoneErrors = problem["errors"]!["phone"]!.AsArray().Select(code => code!.GetValue<string>());
        Assert.Contains("booking.phone.invalid", phoneErrors);
        Assert.False(string.IsNullOrEmpty(problem.Str("traceId")));
    }

    [Fact]
    public async Task BookingRequest_Valid_Returns201WithReferenceCode()
    {
        using var client = factory.CreateClient();
        var body = new
        {
            fullName = "Test Parent",
            phone = "053-1234567",
            email = "parent@example.com",
            preferredDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            childrenCount = 2,
            childrenAges = "3, 5",
            message = "Looking forward to it.",
            language = "en",
        };

        using var response = await client.PostAsJsonAsync(new Uri("/api/v1/booking-requests", UriKind.Relative), body, CancellationToken.None);
        var created = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.StartsWith("RO-10", created.Str("referenceCode"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClientLog_Returns202()
    {
        using var client = factory.CreateClient();
        var body = new { level = "Error", message = "TypeError: boom", url = "http://localhost:5173/he" };

        using var response = await client.PostAsJsonAsync(new Uri("/api/v1/client-logs", UriKind.Relative), body, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    }

    [Fact]
    public async Task Media_UnknownKey_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"/media/thumb/{Guid.NewGuid()}.webp", UriKind.Relative), CancellationToken.None);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsProblemDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("resource.not_found", problem.Str("errorCode"));
        Assert.False(string.IsNullOrEmpty(problem.Str("traceId")));
    }
}
