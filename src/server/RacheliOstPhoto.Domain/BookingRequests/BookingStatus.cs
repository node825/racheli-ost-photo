namespace RacheliOstPhoto.Domain.BookingRequests;

/// <summary>
/// Life cycle of a booking request: New, Contacted, Scheduled, Completed, in that order; Cancelled is reachable
/// from every state except Completed. Transitions go through <see cref="BookingRequest.ChangeStatus"/>.
/// </summary>
public enum BookingStatus
{
    New,
    Contacted,
    Scheduled,
    Completed,
    Cancelled,
}
