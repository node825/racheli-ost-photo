using System.Net;
using System.Net.Http.Json;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>Category administration end to end. The test creates its own row and deletes it, so the seed stays untouched.</summary>
[Collection(SharedApi.Name)]
public class AdminCategoryEndpointsTests(ApiFactory factory)
{
    private static readonly Uri AdminCategoriesUri = new("/api/v1/admin/categories", UriKind.Relative);
    private static readonly Uri PublicCategoriesUri = new("/api/v1/categories", UriKind.Relative);

    [Fact]
    public async Task Create_Update_Deactivate_Reorder_Delete_RoundTrip()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        using var visitor = factory.CreateClient();
        var body = new
        {
            slug = "test-admin-category",
            nameHe = "Test category (Hebrew slot)",
            nameEn = "Test category",
            descriptionHe = "",
            descriptionEn = "",
            isActive = true,
            isListed = true,
        };

        using var create = await admin.PostAsJsonAsync(AdminCategoriesUri, body, CancellationToken.None);
        var created = await JsonAssert.ReadAsync(create);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal("/api/v1/categories/test-admin-category", create.Headers.Location?.ToString());
        Assert.True(created.Bool("isActive"));
        var id = created.Str("id");
        var itemUri = new Uri($"/api/v1/admin/categories/{id}", UriKind.Relative);
        HttpStatusCode deleteStatus;

        try
        {
            var edit = new { nameHe = "Renamed (Hebrew slot)", nameEn = "Renamed", descriptionHe = "Short text", descriptionEn = "Short text", isListed = false, coverPhotoId = (string?)null };
            using (var update = await admin.PutAsJsonAsync(itemUri, edit, CancellationToken.None))
            {
                var updated = await JsonAssert.ReadAsync(update);
                Assert.Equal(HttpStatusCode.OK, update.StatusCode);
                Assert.Equal("Renamed", updated.Str("nameEn"));
                Assert.Equal("test-admin-category", updated.Str("slug"));
                Assert.False(updated.Bool("isListed"));
            }

            using (var deactivate = await admin.PatchAsJsonAsync(new Uri($"/api/v1/admin/categories/{id}/active", UriKind.Relative), new { isActive = false }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
                Assert.False((await JsonAssert.ReadAsync(deactivate)).Bool("isActive"));
            }

            // Only the new row moves (seeded categories start at sort order 1), so deleting it restores the original order.
            using (var reorder = await admin.PutAsJsonAsync(new Uri("/api/v1/admin/categories/reorder", UriKind.Relative), new[] { new { id, sortOrder = 0 } }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.NoContent, reorder.StatusCode);
            }

            var adminList = await admin.GetArrayAsync(AdminCategoriesUri);
            var mine = Assert.Single(adminList, category => category.Str("id") == id);
            Assert.False(mine.Bool("isActive"));
            Assert.Equal(id, adminList[0].Str("id"));

            var publicList = await visitor.GetArrayAsync(PublicCategoriesUri);
            Assert.DoesNotContain(publicList, category => category.Str("id") == id);
        }
        finally
        {
            using var delete = await admin.DeleteAsync(itemUri, CancellationToken.None);
            deleteStatus = delete.StatusCode;
        }

        Assert.Equal(HttpStatusCode.NoContent, deleteStatus);
    }

    [Fact]
    public async Task Delete_SeedCategoryWithPhotos_Returns409HasPhotos()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var chalakaId = await admin.GetCategoryIdAsync("chalaka");

        using var response = await admin.DeleteAsync(new Uri($"/api/v1/admin/categories/{chalakaId}", UriKind.Relative), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("category.has_photos", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }
}
