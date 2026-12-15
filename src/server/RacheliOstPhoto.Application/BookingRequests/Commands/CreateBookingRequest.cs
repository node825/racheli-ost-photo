using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Validation;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Application.BookingRequests.Commands;

/// <summary>The public booking form. Returns the reference code the parent sees on the thank-you screen.</summary>
public sealed record CreateBookingRequestCommand(
    string FullName,
    string Phone,
    string? Email,
    Guid? PackageId,
    DateOnly? PreferredDate,
    int? ChildrenCount,
    string? ChildrenAges,
    string? Message,
    Language Language) : IRequest<Result<BookingRequestCreatedDto>>;

public sealed record BookingRequestCreatedDto(string ReferenceCode);

/// <summary>Server-side rules; the client's Zod schema mirrors every one of them.</summary>
internal sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequestCommand>
{
    public CreateBookingRequestValidator(IClock clock)
    {
        RuleFor(command => command.FullName)
            .NotEmpty().WithErrorCode("booking.full_name.required")
            .MaximumLength(BookingRequest.FullNameMaxLength).WithErrorCode("booking.full_name.too_long");

        RuleFor(command => command.Phone)
            .NotEmpty().WithErrorCode("booking.phone.required")
            .Matches(Patterns.IsraeliPhoneRegex()).WithErrorCode("booking.phone.invalid");

        RuleFor(command => command.Email)
            .EmailAddress().WithErrorCode("booking.email.invalid")
            .MaximumLength(BookingRequest.EmailMaxLength).WithErrorCode("booking.email.too_long")
            .When(command => !string.IsNullOrWhiteSpace(command.Email));

        RuleFor(command => command.PreferredDate)
            .GreaterThanOrEqualTo(_ => clock.TodayUtc).WithErrorCode("booking.preferred_date.past")
            .When(command => command.PreferredDate.HasValue);

        RuleFor(command => command.ChildrenCount)
            .InclusiveBetween(1, 20).WithErrorCode("booking.children_count.out_of_range")
            .When(command => command.ChildrenCount.HasValue);

        RuleFor(command => command.ChildrenAges)
            .MaximumLength(BookingRequest.ChildrenAgesMaxLength).WithErrorCode("booking.children_ages.too_long");

        RuleFor(command => command.Message)
            .MaximumLength(BookingRequest.MessageMaxLength).WithErrorCode("booking.message.too_long");

        RuleFor(command => command.Language)
            .IsInEnum().WithErrorCode("validation.invalid_option");
    }
}

internal sealed class CreateBookingRequestHandler(
    IBookingRequestRepository bookingRequests,
    IPackageRepository packages,
    ISiteSettingsRepository siteSettings,
    IUnitOfWork unitOfWork,
    IEmailSender emailSender)
    : IRequestHandler<CreateBookingRequestCommand, Result<BookingRequestCreatedDto>>
{
    public async Task<Result<BookingRequestCreatedDto>> Handle(CreateBookingRequestCommand request, CancellationToken cancellationToken)
    {
        if (request.PackageId is { } packageId)
        {
            var package = await packages.GetByIdAsync(packageId, cancellationToken);

            if (package is null || !package.IsActive)
            {
                return Result.Failure<BookingRequestCreatedDto>(BookingRequestErrors.PackageUnavailable);
            }
        }

        var referenceNumber = await bookingRequests.GetNextReferenceNumberAsync(cancellationToken);

        var bookingRequest = BookingRequest.Create(
            BookingRequest.FormatReferenceCode(referenceNumber),
            request.FullName,
            request.Phone,
            request.Email,
            request.PackageId,
            request.PreferredDate,
            request.ChildrenCount,
            request.ChildrenAges,
            request.Message,
            request.Language);

        bookingRequests.Add(bookingRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await NotifyAsync(bookingRequest.ReferenceCode, cancellationToken);

        return Result.Success(new BookingRequestCreatedDto(bookingRequest.ReferenceCode));
    }

    /// <summary>Tells Racheli a request arrived. The message carries the reference code only, never the parent's details.</summary>
    private async Task NotifyAsync(string referenceCode, CancellationToken cancellationToken)
    {
        var settings = await siteSettings.GetAsync(cancellationToken);

        if (settings is null || settings.Email.Length == 0)
        {
            return;
        }

        var message = new EmailMessage(
            settings.Email,
            $"New booking request {referenceCode}",
            $"Booking request {referenceCode} is waiting in the admin area.");

        await emailSender.SendAsync(message, cancellationToken);
    }
}
