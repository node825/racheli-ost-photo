using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// The error contract, one test per status: every error is <c>application/problem+json</c> with
/// <c>type</c>, <c>title</c>, <c>status</c>, <c>errorCode</c> and a <c>traceId</c> equal to the correlation id header,
/// and no exception text leaves the server (the Testing environment is not Development).
/// </summary>
[Collection(SharedApi.Name)]
public class ProblemDetailsContractTests(ApiFactory factory)
{
    [Fact]
    public async Task Status400_Validation_CarriesFieldErrors()
    {
        using var client = factory.CreateClient();
        var body = new { fullName = "Test Parent", phone = "12345", language = "He" };

        using var response = await client.PostAsJsonAsync(new Uri("/api/v1/booking-requests", UriKind.Relative), body, CancellationToken.None);
        var problem = await ReadProblemAsync(response);

        AssertContract(response, problem, HttpStatusCode.BadRequest, "validation.failed", "Validation failed", "validation");
        var phoneErrors = problem["errors"]!["phone"]!.AsArray().Select(code => code!.GetValue<string>());
        Assert.Contains("booking.phone.invalid", phoneErrors);
    }

    [Fact]
    public async Task Status401_AdminEndpointWithoutToken()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/admin/photos", UriKind.Relative), CancellationToken.None);
        var problem = await ReadProblemAsync(response);

        AssertContract(response, problem, HttpStatusCode.Unauthorized, "auth.unauthorized", "Unauthorized", typeSlug: null);
        Assert.Null(problem["errors"]);
    }

    [Fact]
    public async Task Status404_UnknownId()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri($"/api/v1/admin/booking-requests/{Guid.NewGuid()}", UriKind.Relative), CancellationToken.None);
        var problem = await ReadProblemAsync(response);

        AssertContract(response, problem, HttpStatusCode.NotFound, "booking.not_found", "Not found", "not-found");
    }

    [Fact]
    public async Task Status404_UnknownRoute()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/no-such-resource/at-all", UriKind.Relative), CancellationToken.None);
        var problem = await ReadProblemAsync(response);

        AssertContract(response, problem, HttpStatusCode.NotFound, "resource.not_found", "Not Found", typeSlug: null);
    }

    [Fact]
    public async Task Status409_IllegalBookingTransition()
    {
        // The seed has no booking requests and the public POST is rate limited, so the row is created through the
        // repository and removed again: the database is shared by every test class.
        var bookingId = await CreateBookingAsync();

        try
        {
            using var client = await factory.CreateAuthenticatedClientAsync();

            using var response = await client.PatchAsJsonAsync(
                new Uri($"/api/v1/admin/booking-requests/{bookingId}/status", UriKind.Relative),
                new { status = "Completed" },
                CancellationToken.None);
            var problem = await ReadProblemAsync(response);

            AssertContract(response, problem, HttpStatusCode.Conflict, "booking.invalid_transition", "Conflict", "conflict");
        }
        finally
        {
            await DeleteBookingAsync(bookingId);
        }
    }

    [Fact]
    public void Status422_FailureErrorType_MapsToUnprocessableEntity()
    {
        // No endpoint in the API returns ErrorType.Failure today: every handler answers with Validation, NotFound,
        // Conflict, Unauthorized, Forbidden or Locked. The mapping is asserted on ApiProblems directly, which is the
        // one place every Result error passes through (ResultExtensions call it for every endpoint).
        var http = new DefaultHttpContext { TraceIdentifier = "trace-422-0001" };
        http.Request.Path = "/api/v1/anything";

        var result = ApiProblems.FromError(Error.Failure("test.failure", "Something went wrong."), http);

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, ApiProblems.StatusCodeFor(ErrorType.Failure));
        var problem = Assert.IsType<ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, problem.StatusCode);
        Assert.Equal("application/problem+json", problem.ContentType);
        Assert.Equal(422, problem.ProblemDetails.Status);
        Assert.Equal("Request could not be processed", problem.ProblemDetails.Title);
        Assert.Equal(ApiProblems.TypeBaseUri + "failure", problem.ProblemDetails.Type);
        Assert.Equal("test.failure", problem.ProblemDetails.Extensions[ApiProblems.ErrorCodeKey]);
        Assert.Equal("trace-422-0001", problem.ProblemDetails.Extensions[ApiProblems.TraceIdKey]);
    }

    [Fact]
    public async Task Status500_UnhandledException_LeaksNothing()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/dev/throw", UriKind.Relative), CancellationToken.None);
        var problem = await ReadProblemAsync(response);

        AssertContract(response, problem, HttpStatusCode.InternalServerError, "server.unhandled", "Unexpected error", "server");
        Assert.Null(problem["detail"]);
        Assert.Null(problem["exception"]);
    }

    private static async Task<JsonNode> ReadProblemAsync(HttpResponseMessage response)
    {
        var problem = await JsonAssert.ReadAsync(response);

        // Exception text never leaves the server outside Development: no type names, messages or stack frames.
        var text = problem.ToJsonString();
        Assert.DoesNotContain("Exception", text, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Forced failure", text, StringComparison.Ordinal);

        return problem;
    }

    /// <summary>
    /// The shared shape. <paramref name="typeSlug"/> is null for responses the framework starts (401 from the
    /// authorization middleware, 404 for an unknown route): they keep the RFC 9110 section link as <c>type</c>,
    /// while every error ApiProblems builds itself uses the project's error namespace.
    /// </summary>
    private static void AssertContract(HttpResponseMessage response, JsonNode problem, HttpStatusCode status, string errorCode, string title, string? typeSlug)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)status, problem.Int("status"));
        Assert.Equal(errorCode, problem.Str("errorCode"));
        Assert.Equal(title, problem.Str("title"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));

        var type = problem.Str("type");
        Assert.True(Uri.IsWellFormedUriString(type, UriKind.Absolute), $"type is not an absolute URI: {type}");

        if (typeSlug is not null)
        {
            Assert.Equal(ApiProblems.TypeBaseUri + typeSlug, type);
        }
    }

    private async Task<Guid> CreateBookingAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var bookings = scope.ServiceProvider.GetRequiredService<IBookingRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var number = await bookings.GetNextReferenceNumberAsync(CancellationToken.None);
        var booking = BookingRequest.Create(
            BookingRequest.FormatReferenceCode(number),
            "Contract Test Parent",
            "053-1234567",
            email: null,
            packageId: null,
            preferredDate: null,
            childrenCount: null,
            childrenAges: null,
            message: null,
            Language.He);

        bookings.Add(booking);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return booking.Id;
    }

    private async Task DeleteBookingAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var bookings = scope.ServiceProvider.GetRequiredService<IBookingRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        if (await bookings.GetByIdAsync(id, CancellationToken.None) is { } booking)
        {
            bookings.Remove(booking);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }
    }
}
