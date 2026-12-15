using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.RateLimiting;
using RacheliOstPhoto.Application.BookingRequests.Commands;
using RacheliOstPhoto.Application.Common.Dispatcher;

namespace RacheliOstPhoto.Api.Endpoints;

public static class BookingRequestEndpoints
{
    public static RouteGroupBuilder MapBookingRequestEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/booking-requests").WithTags("Booking requests");

        group.MapPost("/", async (CreateBookingRequestCommand command, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken)).ToCreatedResult(http))
            .WithName("CreateBookingRequest")
            .WithSummary("Sends a booking request from the public form. Rate limited to 5 per minute per IP.")
            .Accepts<CreateBookingRequestCommand>("application/json")
            .Produces<BookingRequestCreatedDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Booking);

        return api;
    }
}
