using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.BookingRequests;

public static class BookingRequestErrors
{
    public static readonly Error NotFound =
        Error.NotFound("booking.not_found", "The booking request was not found.");

    public static readonly Error PackageUnavailable =
        Error.Validation("booking.package.unavailable", "The chosen package does not exist or is no longer offered.");

    public static Error InvalidTransition(BookingStatus from, BookingStatus to) =>
        Error.Conflict("booking.invalid_transition", $"A booking request cannot move from {from} to {to}.");
}
