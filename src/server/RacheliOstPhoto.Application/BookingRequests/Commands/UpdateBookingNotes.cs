using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.BookingRequests.Commands;

/// <summary>Racheli's private notes on a request; never shown to the parent.</summary>
public sealed record UpdateBookingNotesCommand(Guid Id, string? AdminNotes, Language Language) : IRequest<Result<BookingRequestDto>>;

internal sealed class UpdateBookingNotesValidator : AbstractValidator<UpdateBookingNotesCommand>
{
    public UpdateBookingNotesValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.AdminNotes).MaximumLength(BookingRequest.AdminNotesMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class UpdateBookingNotesHandler(
    IBookingRequestRepository bookingRequests,
    IPackageRepository packages,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateBookingNotesCommand, Result<BookingRequestDto>>
{
    public async Task<Result<BookingRequestDto>> Handle(UpdateBookingNotesCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRequests.GetByIdAsync(request.Id, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<BookingRequestDto>(BookingRequestErrors.NotFound);
        }

        booking.UpdateAdminNotes(request.AdminNotes);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var packageName = await BookingPackageName.ResolveAsync(packages, booking.PackageId, request.Language, cancellationToken);
        return Result.Success(booking.ToDto(packageName));
    }
}
