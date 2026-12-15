using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Http;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.BookingRequests;
using RacheliOstPhoto.Application.BookingRequests.Commands;
using RacheliOstPhoto.Application.BookingRequests.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.BookingRequests;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>Racheli's inbox: every booking request, its place in the status state machine and her private notes.</summary>
public static class AdminBookingRequestEndpoints
{
    public static RouteGroupBuilder MapAdminBookingRequestEndpoints(this RouteGroupBuilder admin)
    {
        // The 401 is documented once on the group: the AdminOnly policy guards every endpoint below.
        var group = admin.MapGroup("/booking-requests")
            .WithTags("Admin: Booking requests")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async ([AsParameters] PagingParams paging, BookingStatus? status, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetBookingRequestsQuery(status, paging.ToPaging(), paging.ToSort(), http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetBookingRequests")
            .WithSummary("Booking requests, newest first, optionally filtered by status (New, Contacted, Scheduled, Completed, Cancelled). Sort by -createdAt, preferredDate or status.")
            .Produces<PagedResult<BookingRequestDto>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetBookingRequestQuery(id, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetBookingRequest")
            .WithSummary("One booking request with its WhatsApp link and the statuses it may move to.")
            .Produces<BookingRequestDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/status", async (Guid id, ChangeBookingStatusRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ChangeBookingStatusCommand(id, request.Status, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminChangeBookingStatus")
            .WithSummary("Moves a request along New, Contacted, Scheduled, Completed (Cancelled from any state but Completed). An illegal move answers 409 booking.invalid_transition.")
            .Accepts<ChangeBookingStatusRequest>("application/json")
            .Produces<BookingRequestDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}/notes", async (Guid id, UpdateBookingNotesRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new UpdateBookingNotesCommand(id, request.AdminNotes, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdateBookingNotes")
            .WithSummary("Replaces the private admin notes on a request; never shown to the parent.")
            .Accepts<UpdateBookingNotesRequest>("application/json")
            .Produces<BookingRequestDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>The status body <c>{ status }</c>; the route supplies the id.</summary>
public sealed record ChangeBookingStatusRequest(BookingStatus Status);

/// <summary>The notes body <c>{ adminNotes }</c>; null or empty clears the notes.</summary>
public sealed record UpdateBookingNotesRequest(string? AdminNotes);
