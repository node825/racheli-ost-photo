using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.BookingRequests;

public interface IBookingRequestRepository : IRepository<BookingRequest>
{
    /// <summary>The number for the next reference code: one past the highest issued so far, starting at 1001.</summary>
    Task<int> GetNextReferenceNumberAsync(CancellationToken cancellationToken);
}
