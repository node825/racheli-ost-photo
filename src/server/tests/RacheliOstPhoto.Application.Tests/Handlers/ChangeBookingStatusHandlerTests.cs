using RacheliOstPhoto.Application.BookingRequests;
using RacheliOstPhoto.Application.BookingRequests.Commands;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Handlers;

/// <summary>The booking state machine as seen through the command: legal moves save, illegal ones answer a conflict.</summary>
public sealed class ChangeBookingStatusHandlerTests
{
    private static readonly DateTime Now = new(2026, 10, 22, 10, 30, 0, DateTimeKind.Utc);

    private readonly FakeBookingRequestRepository _bookings = new();
    private readonly FakePackageRepository _packages = new();
    private readonly FakeClock _clock = new(Now);
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Handle_NewToContacted_SucceedsStampsContactedAtAndSavesOnce()
    {
        var booking = TestData.Booking();
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Contacted);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Contacted, booking.Status);
        Assert.Equal(Now, booking.ContactedAt);
        Assert.Null(booking.ScheduledAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ContactedToScheduled_StampsScheduledAtFromTheClock()
    {
        var booking = TestData.Booking(status: BookingStatus.Contacted);
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Scheduled);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now, booking.ScheduledAt);
        Assert.Equal(BookingStatus.Scheduled, result.Value.Status);
    }

    [Fact]
    public async Task Handle_ReturnsTheDtoWithStatusAndRemainingMoves()
    {
        var booking = TestData.Booking();
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Contacted);

        BookingRequestDto dto = result.Value;
        Assert.Equal(booking.Id, dto.Id);
        Assert.Equal(BookingStatus.Contacted, dto.Status);
        Assert.Equal([BookingStatus.Scheduled, BookingStatus.Cancelled], dto.AllowedTransitions);
        Assert.Equal("https://wa.me/972501234567", dto.WhatsAppLink);
    }

    [Theory]
    [InlineData(BookingStatus.New, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Contacted, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Scheduled, BookingStatus.Completed)]
    [InlineData(BookingStatus.Scheduled, BookingStatus.Cancelled)]
    public async Task Handle_LegalMove_ChangesTheStatus(BookingStatus from, BookingStatus to)
    {
        var booking = TestData.Booking(status: from);
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, to);

        Assert.True(result.IsSuccess);
        Assert.Equal(to, booking.Status);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_IllegalMove_FailsWithInvalidTransitionConflict()
    {
        var booking = TestData.Booking();
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Scheduled);

        Assert.True(result.IsFailure);
        Assert.Equal("booking.invalid_transition", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Theory]
    [InlineData(BookingStatus.New, BookingStatus.Scheduled)]
    [InlineData(BookingStatus.New, BookingStatus.Completed)]
    [InlineData(BookingStatus.New, BookingStatus.New)]
    [InlineData(BookingStatus.Scheduled, BookingStatus.Contacted)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.New)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Contacted)]
    public async Task Handle_IllegalMove_KeepsTheStatusAndSavesNothing(BookingStatus from, BookingStatus to)
    {
        var booking = TestData.Booking(status: from);
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, to);

        Assert.Equal("booking.invalid_transition", result.Error.Code);
        Assert.Equal(from, booking.Status);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UnknownBooking_FailsWithNotFound()
    {
        var result = await Handle(Guid.CreateVersion7(), BookingStatus.Contacted);

        Assert.Equal("booking.not_found", result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(Language.He, "Package He")]
    [InlineData(Language.En, "Package En")]
    public async Task Handle_ResolvesThePackageNameInTheRequestedLanguage(Language language, string expectedName)
    {
        var package = TestData.Package();
        _packages.Items.Add(package);
        var booking = TestData.Booking(packageId: package.Id);
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Contacted, language);

        Assert.Equal(expectedName, result.Value.PackageName);
    }

    [Fact]
    public async Task Handle_WithoutAPackage_LeavesThePackageNameNull()
    {
        var booking = TestData.Booking();
        _bookings.Items.Add(booking);

        var result = await Handle(booking.Id, BookingStatus.Contacted);

        Assert.Null(result.Value.PackageName);
    }

    private Task<Result<BookingRequestDto>> Handle(Guid id, BookingStatus status, Language language = Language.He) =>
        new ChangeBookingStatusHandler(_bookings, _packages, _clock, _unitOfWork)
            .Handle(new ChangeBookingStatusCommand(id, status, language), CancellationToken.None);
}
