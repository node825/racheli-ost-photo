using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// The admin inbox. The seed has no booking requests and the public POST is rate limited, so every test creates
/// its own rows through the repositories and removes them again: the database is shared by every test class.
/// </summary>
[Collection(SharedApi.Name)]
public class AdminBookingRequestEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly Uri ListUri = new("/api/v1/admin/booking-requests", UriKind.Relative);

    private Guid _newBookingId;
    private Guid _contactedBookingId;

    public async Task InitializeAsync()
    {
        _newBookingId = await CreateBookingAsync("Admin Test Parent One");
        _contactedBookingId = await CreateBookingAsync("Admin Test Parent Two", booking => booking.ChangeStatus(BookingStatus.Contacted, DateTime.UtcNow));
    }

    public Task DisposeAsync() => DeleteBookingsAsync(_newBookingId, _contactedBookingId);

    [Fact]
    public async Task List_FilteredByStatus_ReturnsOnlyThatStatus()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/api/v1/admin/booking-requests?status=Contacted&pageSize=100", UriKind.Relative), CancellationToken.None);
        var page = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = page.Arr("items");
        Assert.All(items, item => Assert.Equal("Contacted", item!.Str("status")));
        Assert.Contains(items, item => item!.Str("id") == _contactedBookingId.ToString());
        Assert.DoesNotContain(items, item => item!.Str("id") == _newBookingId.ToString());
    }

    [Fact]
    public async Task List_Paged_ReturnsOneItemAndTheTotals()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/api/v1/admin/booking-requests?page=1&pageSize=1", UriKind.Relative), CancellationToken.None);
        var page = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(page.Arr("items"));
        Assert.Equal(1, page.Int("page"));
        Assert.Equal(1, page.Int("pageSize"));
        Assert.True(page.Int("totalCount") >= 2);
        Assert.True(page.Bool("hasMore"));
    }

    [Fact]
    public async Task GetById_ReturnsTheRequestWithItsAllowedTransitions()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(ItemUri(_newBookingId), CancellationToken.None);
        var booking = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Admin Test Parent One", booking.Str("fullName"));
        Assert.Equal("New", booking.Str("status"));
        Assert.StartsWith(BookingRequest.ReferenceCodePrefix, booking.Str("referenceCode"), StringComparison.Ordinal);
        Assert.Equal(["Contacted", "Cancelled"], booking.Arr("allowedTransitions").Select(status => status!.GetValue<string>()).ToArray());
    }

    [Fact]
    public async Task ChangeStatus_LegalTransition_Returns200WithTheNewStatus()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PatchAsJsonAsync(ItemUri(_newBookingId, "/status"), new { status = "Contacted" }, CancellationToken.None);
        var booking = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Contacted", booking.Str("status"));
        Assert.NotNull(booking["contactedAt"]);
    }

    [Fact]
    public async Task ChangeStatus_IllegalTransition_Returns409InvalidTransition()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PatchAsJsonAsync(ItemUri(_newBookingId, "/status"), new { status = "Completed" }, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("booking.invalid_transition", problem.Str("errorCode"));
        Assert.Equal(409, problem.Int("status"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task UpdateNotes_RoundTripsThroughGetById()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();
        const string notes = "Call back after 17:00; prefers WhatsApp.";

        using var put = await client.PutAsJsonAsync(ItemUri(_newBookingId, "/notes"), new { adminNotes = notes }, CancellationToken.None);
        var updated = await JsonAssert.ReadAsync(put);

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(notes, updated.Str("adminNotes"));

        using var get = await client.GetAsync(ItemUri(_newBookingId), CancellationToken.None);
        var reloaded = await JsonAssert.ReadAsync(get);

        Assert.Equal(notes, reloaded.Str("adminNotes"));
    }

    [Fact]
    public async Task GetById_Unknown_Returns404NotFound()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(ItemUri(Guid.NewGuid()), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("booking.not_found", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task List_WithoutToken_Returns401ProblemDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ListUri, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("auth.unauthorized", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    private static Uri ItemUri(Guid id, string suffix = "") =>
        new($"/api/v1/admin/booking-requests/{id}{suffix}", UriKind.Relative);

    /// <summary>Creates a request the way the public form would, then applies an optional change before saving.</summary>
    private async Task<Guid> CreateBookingAsync(string fullName, Action<BookingRequest>? arrange = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var bookings = scope.ServiceProvider.GetRequiredService<IBookingRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var number = await bookings.GetNextReferenceNumberAsync(CancellationToken.None);
        var booking = BookingRequest.Create(
            BookingRequest.FormatReferenceCode(number),
            fullName,
            "053-1234567",
            email: null,
            packageId: null,
            preferredDate: null,
            childrenCount: null,
            childrenAges: null,
            message: null,
            Language.He);

        arrange?.Invoke(booking);
        bookings.Add(booking);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return booking.Id;
    }

    private async Task DeleteBookingsAsync(params Guid[] ids)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var bookings = scope.ServiceProvider.GetRequiredService<IBookingRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        foreach (var id in ids)
        {
            if (await bookings.GetByIdAsync(id, CancellationToken.None) is { } booking)
            {
                bookings.Remove(booking);
            }
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }
}
