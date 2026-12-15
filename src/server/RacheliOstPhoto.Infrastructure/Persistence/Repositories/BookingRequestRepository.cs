using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.BookingRequests;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class BookingRequestRepository(AppDbContext context)
    : Repository<BookingRequest>(context), IBookingRequestRepository
{
    private const int FirstReferenceNumber = 1001;

    /// <summary>
    /// Reference numbers only ever grow, so the most recently created request carries the highest one.
    /// The unique index on ReferenceCode catches the rare race between two simultaneous requests.
    /// </summary>
    public async Task<int> GetNextReferenceNumberAsync(CancellationToken cancellationToken)
    {
        var latestCode = await Set
            .OrderByDescending(request => request.CreatedAt)
            .Select(request => request.ReferenceCode)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestCode is null)
        {
            return FirstReferenceNumber;
        }

        var digits = latestCode[BookingRequest.ReferenceCodePrefix.Length..];
        return int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture) + 1;
    }
}
