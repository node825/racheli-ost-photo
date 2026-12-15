using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.BookingRequests.Commands;

/// <summary>Moves a request along its state machine; an illegal move answers 409 booking.invalid_transition.</summary>
public sealed record ChangeBookingStatusCommand(Guid Id, BookingStatus Status, Language Language) : IRequest<Result<BookingRequestDto>>;

internal sealed class ChangeBookingStatusValidator : AbstractValidator<ChangeBookingStatusCommand>
{
    public ChangeBookingStatusValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.Status).IsInEnum().WithErrorCode("validation.invalid_option");
    }
}

internal sealed class ChangeBookingStatusHandler(
    IBookingRequestRepository bookingRequests,
    IPackageRepository packages,
    IClock clock,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ChangeBookingStatusCommand, Result<BookingRequestDto>>
{
    public async Task<Result<BookingRequestDto>> Handle(ChangeBookingStatusCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRequests.GetByIdAsync(request.Id, cancellationToken);
        if (booking is null)
        {
            return Result.Failure<BookingRequestDto>(BookingRequestErrors.NotFound);
        }

        var changed = booking.ChangeStatus(request.Status, clock.UtcNow);
        if (changed.IsFailure)
        {
            return Result.Failure<BookingRequestDto>(changed.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var packageName = await BookingPackageName.ResolveAsync(packages, booking.PackageId, request.Language, cancellationToken);
        return Result.Success(booking.ToDto(packageName));
    }
}

/// <summary>Resolves the localised package name for one booking request after a command.</summary>
internal static class BookingPackageName
{
    public static async Task<string?> ResolveAsync(IPackageRepository packages, Guid? packageId, Language language, CancellationToken cancellationToken)
    {
        if (packageId is not { } id)
        {
            return null;
        }

        var package = await packages.GetByIdAsync(id, cancellationToken);
        return package is null ? null : language.Pick(package.NameHe, package.NameEn);
    }
}
