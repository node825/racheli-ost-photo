using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>Admin CRUD on testimonials, checked against what the public site shows. Seed rows are never touched.</summary>
[Collection(SharedApi.Name)]
public class AdminTestimonialEndpointsTests(ApiFactory factory)
{
    private static readonly Uri AdminUri = new("/api/v1/admin/testimonials", UriKind.Relative);
    private static readonly Uri PublicUri = new("/api/v1/testimonials", UriKind.Relative);

    [Fact]
    public async Task GetAll_IncludesTheUnpublishedTestimonialsThePublicSiteHides()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var adminResponse = await client.GetAsync(AdminUri, CancellationToken.None);
        var all = (await JsonAssert.ReadAsync(adminResponse)).AsArray();
        using var publicResponse = await client.GetAsync(PublicUri, CancellationToken.None);
        var published = (await JsonAssert.ReadAsync(publicResponse)).AsArray();

        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
        Assert.Contains(all, testimonial => !testimonial!.Bool("isPublished"));
        Assert.True(all.Count > published.Count);
        Assert.Equal(all.Where(testimonial => testimonial!.Bool("isPublished")).Count(), published.Count);
    }

    [Fact]
    public async Task Lifecycle_CreateUnpublished_Publish_Update_Delete_IsMirroredOnThePublicSite()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        Guid? id = null;

        try
        {
            var create = new { authorName = "Test Parent", textHe = "Hebrew text (test)", textEn = "English text (test)", photoId = (Guid?)null, isPublished = false };
            using var created = await client.PostAsJsonAsync(AdminUri, create, CancellationToken.None);
            var testimonial = await JsonAssert.ReadAsync(created);
            id = testimonial["id"]!.GetValue<Guid>();

            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            Assert.Equal($"/api/v1/admin/testimonials/{id}", created.Headers.Location?.ToString());
            Assert.False(testimonial.Bool("isPublished"));
            Assert.Equal("English text (test)", testimonial.Str("textEn"));
            Assert.DoesNotContain(id.Value, await PublicIdsAsync(client));

            using var published = await client.PatchAsJsonAsync(ItemUri(id.Value, "/published"), new { isPublished = true }, CancellationToken.None);

            Assert.Equal(HttpStatusCode.OK, published.StatusCode);
            Assert.True((await JsonAssert.ReadAsync(published)).Bool("isPublished"));
            Assert.Contains(id.Value, await PublicIdsAsync(client));

            var update = new { authorName = "Updated Parent", textHe = "Hebrew text (updated)", textEn = "English text (updated)", photoId = (Guid?)null, sortOrder = 99 };
            using var updated = await client.PutAsJsonAsync(ItemUri(id.Value), update, CancellationToken.None);
            var afterUpdate = await JsonAssert.ReadAsync(updated);

            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            Assert.Equal("Updated Parent", afterUpdate.Str("authorName"));
            Assert.Equal(99, afterUpdate.Int("sortOrder"));
            Assert.True(afterUpdate.Bool("isPublished"));

            using var deleted = await client.DeleteAsync(ItemUri(id.Value), CancellationToken.None);

            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            Assert.DoesNotContain(id.Value, await PublicIdsAsync(client));

            using var deletedAgain = await client.DeleteAsync(ItemUri(id.Value), CancellationToken.None);
            var problem = await JsonAssert.ReadAsync(deletedAgain);

            Assert.Equal(HttpStatusCode.NotFound, deletedAgain.StatusCode);
            Assert.Equal("testimonial.not_found", problem.Str("errorCode"));
        }
        finally
        {
            if (id is { } created)
            {
                await RemoveIfPresentAsync(created);
            }
        }
    }

    private static Uri ItemUri(Guid id, string suffix = "") =>
        new($"/api/v1/admin/testimonials/{id}{suffix}", UriKind.Relative);

    private static async Task<HashSet<Guid>> PublicIdsAsync(HttpClient client)
    {
        using var response = await client.GetAsync(PublicUri, CancellationToken.None);
        var testimonials = (await JsonAssert.ReadAsync(response)).AsArray();

        return testimonials.Select(testimonial => testimonial!["id"]!.GetValue<Guid>()).ToHashSet();
    }

    /// <summary>Cleans up when an assertion fails half way, so the shared database is left as the seed made it.</summary>
    private async Task RemoveIfPresentAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var testimonials = scope.ServiceProvider.GetRequiredService<ITestimonialRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        if (await testimonials.GetByIdAsync(id, CancellationToken.None) is { } testimonial)
        {
            testimonials.Remove(testimonial);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
    }
}
