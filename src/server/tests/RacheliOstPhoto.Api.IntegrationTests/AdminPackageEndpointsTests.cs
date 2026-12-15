using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>Package administration end to end. The API has no DELETE for packages, so the test row leaves through the repository.</summary>
[Collection(SharedApi.Name)]
public class AdminPackageEndpointsTests(ApiFactory factory)
{
    private static readonly Uri AdminPackagesUri = new("/api/v1/admin/packages", UriKind.Relative);
    private static readonly Uri PublicPackagesUri = new("/api/v1/packages", UriKind.Relative);

    [Fact]
    public async Task Create_Update_Deactivate_Reorder_RoundTrip()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        using var visitor = factory.CreateClient();
        var body = new
        {
            slug = "test-admin-package",
            nameHe = "Test package (Hebrew slot)",
            nameEn = "Test package",
            descriptionHe = "",
            descriptionEn = "",
            priceIls = 990,
            durationMinutes = 60,
            includedPhotos = 12,
            isHighlighted = false,
            features = new[]
            {
                new { textHe = "Feature one (Hebrew slot)", textEn = "Feature one" },
                new { textHe = "Feature two (Hebrew slot)", textEn = "Feature two" },
            },
        };

        using var create = await admin.PostAsJsonAsync(AdminPackagesUri, body, CancellationToken.None);
        var created = await JsonAssert.ReadAsync(create);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.True(created.Bool("isActive"));
        Assert.False(created.Bool("isSample"));
        Assert.Equal(2, created.Arr("features").Count);
        var id = Guid.Parse(created.Str("id"));
        var itemUri = new Uri($"/api/v1/admin/packages/{id}", UriKind.Relative);

        try
        {
            var edit = new
            {
                nameHe = "Renamed (Hebrew slot)",
                nameEn = "Renamed package",
                descriptionHe = "",
                descriptionEn = "",
                priceIls = 1090,
                durationMinutes = 90,
                includedPhotos = 20,
                isHighlighted = true,
                features = new[] { new { textHe = "Only feature (Hebrew slot)", textEn = "Only feature" } },
            };
            using (var update = await admin.PutAsJsonAsync(itemUri, edit, CancellationToken.None))
            {
                var updated = await JsonAssert.ReadAsync(update);
                Assert.Equal(HttpStatusCode.OK, update.StatusCode);
                Assert.Equal("Renamed package", updated.Str("nameEn"));
                Assert.Equal(1090m, updated.Dec("priceIls"));
                Assert.True(updated.Bool("isHighlighted"));
                Assert.Equal("Only feature", Assert.Single(updated.Arr("features")).Str("textEn"));
            }

            using (var deactivate = await admin.PatchAsJsonAsync(new Uri($"/api/v1/admin/packages/{id}/active", UriKind.Relative), new { isActive = false }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
                Assert.False((await JsonAssert.ReadAsync(deactivate)).Bool("isActive"));
            }

            // Only the new row moves (seeded packages start at sort order 1), so removing it restores the original order.
            using (var reorder = await admin.PutAsJsonAsync(new Uri("/api/v1/admin/packages/reorder", UriKind.Relative), new[] { new { id, sortOrder = 0 } }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.NoContent, reorder.StatusCode);
            }

            var adminList = await admin.GetArrayAsync(AdminPackagesUri);
            var mine = Assert.Single(adminList, package => package.Str("id") == id.ToString());
            Assert.False(mine.Bool("isActive"));
            Assert.Equal(id.ToString(), adminList[0].Str("id"));

            var publicList = await visitor.GetArrayAsync(PublicPackagesUri);
            Assert.DoesNotContain(publicList, package => package.Str("id") == id.ToString());
        }
        finally
        {
            await RemovePackageAsync(id);
        }
    }

    /// <summary>Spec section 8 defines no DELETE for packages, so the row is removed the way a command would: repository plus unit of work.</summary>
    private async Task RemovePackageAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var packages = scope.ServiceProvider.GetRequiredService<IPackageRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var package = await packages.GetWithFeaturesAsync(id, CancellationToken.None);
        if (package is not null)
        {
            packages.Remove(package);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
    }
}
