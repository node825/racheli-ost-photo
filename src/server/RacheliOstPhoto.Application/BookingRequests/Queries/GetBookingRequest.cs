using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.BookingRequests.Queries;

public sealed record GetBookingRequestQuery(Guid Id, Language Language) : IRequest<Result<BookingRequestDto>>;

internal sealed class GetBookingRequestValidator : AbstractValidator<GetBookingRequestQuery>
{
    public GetBookingRequestValidator()
    {
        RuleFor(query => query.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class GetBookingRequestHandler(IAppDbContext db) : IRequestHandler<GetBookingRequestQuery, Result<BookingRequestDto>>
{
    public async Task<Result<BookingRequestDto>> Handle(GetBookingRequestQuery request, CancellationToken cancellationToken)
    {
        var booking = await db.BookingRequests.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<BookingRequestDto>(BookingRequestErrors.NotFound);
        }

        var packageNames = await PackageNames.LoadAsync(db, request.Language, cancellationToken);
        return Result.Success(booking.ToDto(packageNames.GetValueOrDefault(booking.PackageId ?? Guid.Empty)));
    }
}
