using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// The FAQ editor. The one seed item that gets reordered is put back in <c>finally</c>, and the created item is
/// deleted, so the public FAQ tests keep seeing the seed exactly as shipped.
/// </summary>
[Collection(SharedApi.Name)]
public class AdminFaqEndpointsTests(ApiFactory factory)
{
    private static readonly Uri AdminUri = new("/api/v1/admin/faq", UriKind.Relative);
    private static readonly Uri ReorderUri = new("/api/v1/admin/faq/reorder", UriKind.Relative);
    private static readonly Uri PublicUri = new("/api/v1/faq", UriKind.Relative);

    [Fact]
    public async Task Lifecycle_CreateInactive_Update_Reorder_Delete()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        Guid? id = null;
        JsonNode? seedNeighbour = null;

        try
        {
            var create = new { section = "After", questionHe = "Question (test)", questionEn = "Question (test)", answerHe = "Answer (test)", answerEn = "Answer (test)", isActive = false };
            using var created = await client.PostAsJsonAsync(AdminUri, create, CancellationToken.None);
            var item = await JsonAssert.ReadAsync(created);
            id = item["id"]!.GetValue<Guid>();

            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            Assert.Equal($"/api/v1/admin/faq/{id}", created.Headers.Location?.ToString());
            Assert.Equal("After", item.Str("section"));
            Assert.False(item.Bool("isActive"));

            // The admin list is flat and includes the inactive item; the public, grouped endpoint does not.
            var all = await AdminItemsAsync(client);
            Assert.Contains(all, faq => faq!.Str("id") == id.Value.ToString());
            Assert.True(all.Count > await PublicItemCountAsync(client));

            var update = new { section = "After", questionHe = "Question (updated)", questionEn = "Question (updated)", answerHe = "Answer (updated)", answerEn = "Answer (updated)", isActive = false };
            using var updated = await client.PutAsJsonAsync(ItemUri(id.Value), update, CancellationToken.None);
            var afterUpdate = await JsonAssert.ReadAsync(updated);

            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
            Assert.Equal("Question (updated)", afterUpdate.Str("questionEn"));

            // Swap positions with the last seed item of the same section, check, then put the seed item back.
            seedNeighbour = all.Last(faq => faq!.Str("section") == "After" && faq.Str("id") != id.Value.ToString())!;
            var seedId = seedNeighbour["id"]!.GetValue<Guid>();
            var seedOrder = seedNeighbour.Int("sortOrder");
            var createdOrder = afterUpdate.Int("sortOrder");

            using var reordered = await client.PutAsJsonAsync(ReorderUri, new[] { new { id = seedId, sortOrder = createdOrder }, new { id = id.Value, sortOrder = seedOrder } }, CancellationToken.None);

            Assert.Equal(HttpStatusCode.NoContent, reordered.StatusCode);
            var afterReorder = await AdminItemsAsync(client);
            Assert.Equal(createdOrder, afterReorder.Single(faq => faq!.Str("id") == seedId.ToString()).Int("sortOrder"));
            Assert.Equal(seedOrder, afterReorder.Single(faq => faq!.Str("id") == id.Value.ToString()).Int("sortOrder"));

            using var restored = await client.PutAsJsonAsync(ReorderUri, new[] { new { id = seedId, sortOrder = seedOrder } }, CancellationToken.None);
            Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);

            using var deleted = await client.DeleteAsync(ItemUri(id.Value), CancellationToken.None);

            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            Assert.DoesNotContain(await AdminItemsAsync(client), faq => faq!.Str("id") == id.Value.ToString());
        }
        finally
        {
            await RestoreAsync(id, seedNeighbour);
        }
    }

    [Fact]
    public async Task Reorder_UnknownId_Returns404()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PutAsJsonAsync(ReorderUri, new[] { new { id = Guid.NewGuid(), sortOrder = 0 } }, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("faq.not_found", problem.Str("errorCode"));
    }

    private static Uri ItemUri(Guid id) => new($"/api/v1/admin/faq/{id}", UriKind.Relative);

    private static async Task<JsonArray> AdminItemsAsync(HttpClient client)
    {
        using var response = await client.GetAsync(AdminUri, CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await JsonAssert.ReadAsync(response)).AsArray();
    }

    private static async Task<int> PublicItemCountAsync(HttpClient client)
    {
        using var response = await client.GetAsync(PublicUri, CancellationToken.None);
        var sections = (await JsonAssert.ReadAsync(response)).AsArray();
        return sections.Sum(section => section!.Arr("items").Count);
    }

    /// <summary>Puts the seed item back where it was and removes the created one, whatever state the test stopped in.</summary>
    private async Task RestoreAsync(Guid? createdId, JsonNode? seedNeighbour)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var faqItems = scope.ServiceProvider.GetRequiredService<IFaqItemRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        if (seedNeighbour is not null && await faqItems.GetByIdAsync(seedNeighbour["id"]!.GetValue<Guid>(), CancellationToken.None) is { } seedItem)
        {
            seedItem.SetSortOrder(seedNeighbour.Int("sortOrder"));
        }

        if (createdId is { } id && await faqItems.GetByIdAsync(id, CancellationToken.None) is { } createdItem)
        {
            faqItems.Remove(createdItem);
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }
}
