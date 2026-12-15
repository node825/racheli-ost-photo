using RacheliOstPhoto.Application.BookingRequests.Commands;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Handlers;

/// <summary>The public booking form: a reference code is issued, the request is stored as New and Racheli is told once.</summary>
public sealed class CreateBookingRequestHandlerTests
{
    private readonly FakeBookingRequestRepository _bookings = new();
    private readonly FakePackageRepository _packages = new();
    private readonly FakeSiteSettingsRepository _settings = new(TestData.Settings(email: "racheli@example.com"));
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeEmailSender _emails = new();

    [Fact]
    public async Task Handle_ValidRequest_ReturnsTheNextReferenceCode()
    {
        _bookings.NextReferenceNumber = 1042;

        var result = await Handle(Command());

        Assert.True(result.IsSuccess);
        Assert.Equal("RO-1042", result.Value.ReferenceCode);
    }

    [Fact]
    public async Task Handle_ValidRequest_StoresTheBookingAsNew()
    {
        var result = await Handle(Command());

        var stored = Assert.Single(_bookings.Added);
        Assert.Equal(BookingStatus.New, stored.Status);
        Assert.Equal(result.Value.ReferenceCode, stored.ReferenceCode);
        Assert.Equal("Parent Name", stored.FullName);
        Assert.Equal("0501234567", stored.Phone);
        Assert.Equal(2, stored.ChildrenCount);
        Assert.Equal(Language.He, stored.Language);
    }

    [Fact]
    public async Task Handle_ValidRequest_SavesExactlyOnce()
    {
        await Handle(Command());

        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ValidRequest_NotifiesRacheliOnceWithTheCodeOnly()
    {
        var result = await Handle(Command());

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("racheli@example.com", email.To);
        Assert.Contains(result.Value.ReferenceCode, email.Subject, StringComparison.Ordinal);
        Assert.Contains(result.Value.ReferenceCode, email.Body, StringComparison.Ordinal);

        // The notification must never carry the parent's personal details.
        Assert.DoesNotContain("Parent Name", email.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("0501234567", email.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_WithoutASettingsRow_SucceedsAndSendsNothing()
    {
        var handler = new CreateBookingRequestHandler(_bookings, _packages, new FakeSiteSettingsRepository(), _unitOfWork, _emails);

        var result = await handler.Handle(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(_emails.Sent);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WhenSettingsHaveNoEmail_SkipsTheNotification()
    {
        var handler = new CreateBookingRequestHandler(_bookings, _packages, new FakeSiteSettingsRepository(TestData.Settings(email: string.Empty)), _unitOfWork, _emails);

        var result = await handler.Handle(Command(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Handle_ActivePackage_IsAccepted()
    {
        var package = TestData.Package();
        _packages.Items.Add(package);

        var result = await Handle(Command(package.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(package.Id, Assert.Single(_bookings.Added).PackageId);
    }

    [Fact]
    public async Task Handle_UnknownPackage_FailsWithPackageUnavailable()
    {
        var result = await Handle(Command(Guid.CreateVersion7()));

        Assert.True(result.IsFailure);
        Assert.Equal("booking.package.unavailable", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task Handle_InactivePackage_FailsWithPackageUnavailable()
    {
        var package = TestData.Package(isActive: false);
        _packages.Items.Add(package);

        var result = await Handle(Command(package.Id));

        Assert.Equal("booking.package.unavailable", result.Error.Code);
    }

    [Fact]
    public async Task Handle_RejectedPackage_StoresNothingSavesNothingAndSendsNothing()
    {
        await Handle(Command(Guid.CreateVersion7()));

        Assert.Empty(_bookings.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Handle_KeepsTheLanguageTheParentUsed()
    {
        await Handle(Command() with { Language = Language.En });

        Assert.Equal(Language.En, Assert.Single(_bookings.Added).Language);
    }

    private static CreateBookingRequestCommand Command(Guid? packageId = null) =>
        new(
            "Parent Name",
            "0501234567",
            "parent@example.com",
            packageId,
            PreferredDate: null,
            ChildrenCount: 2,
            ChildrenAges: "3, 5",
            Message: "Hello",
            Language.He);

    private Task<Result<BookingRequestCreatedDto>> Handle(CreateBookingRequestCommand command) =>
        new CreateBookingRequestHandler(_bookings, _packages, _settings, _unitOfWork, _emails).Handle(command, CancellationToken.None);
}
