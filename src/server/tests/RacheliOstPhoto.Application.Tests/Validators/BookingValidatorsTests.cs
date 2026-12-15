using RacheliOstPhoto.Application.BookingRequests.Commands;
using RacheliOstPhoto.Application.BookingRequests.Queries;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>The public booking form rules, with the clock frozen on 2026-10-22 so the date rule is deterministic.</summary>
public sealed class CreateBookingRequestValidatorTests
{
    private static readonly FakeClock Clock = FakeClock.At(2026, 10, 22);
    private static readonly DateOnly Today = Clock.TodayUtc;

    private readonly CreateBookingRequestValidator _validator = new(Clock);

    [Fact]
    public void MinimalRequest_NameAndPhoneOnly_Passes() =>
        ValidatorAssert.Passes(_validator, Command());

    [Fact]
    public void FullRequest_Passes() =>
        ValidatorAssert.Passes(_validator, Command(
            email: "parent@example.com",
            preferredDate: Today.AddDays(14),
            childrenCount: 3,
            childrenAges: "2, 5, 7",
            message: "Looking for an outdoor session."));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FullName_Empty_IsRequired(string fullName) =>
        ValidatorAssert.Fails(_validator, Command(fullName: fullName), "FullName", "booking.full_name.required");

    [Fact]
    public void FullName_AtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command(fullName: new string('a', BookingRequest.FullNameMaxLength)));

    [Fact]
    public void FullName_OneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(fullName: new string('a', BookingRequest.FullNameMaxLength + 1)), "FullName", "booking.full_name.too_long");

    [Fact]
    public void Phone_Empty_IsRequired() =>
        ValidatorAssert.Fails(_validator, Command(phone: string.Empty), "Phone", "booking.phone.required");

    [Theory]
    [InlineData("0501234567")]
    [InlineData("050-1234567")]
    [InlineData("02-1234567")]
    public void Phone_Israeli_Passes(string phone) =>
        ValidatorAssert.Passes(_validator, Command(phone: phone));

    [Theory]
    [InlineData("050123456")]
    [InlineData("+972501234567")]
    [InlineData("050 1234567")]
    [InlineData("0612345678")]
    public void Phone_NotIsraeli_IsInvalid(string phone) =>
        ValidatorAssert.Fails(_validator, Command(phone: phone), "Phone", "booking.phone.invalid");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Email_Missing_IsAllowed(string? email) =>
        ValidatorAssert.Passes(_validator, Command(email: email));

    [Fact]
    public void Email_WithoutAnAtSign_IsInvalid() =>
        ValidatorAssert.Fails(_validator, Command(email: "parent.example.com"), "Email", "booking.email.invalid");

    [Fact]
    public void Email_AtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command(email: "a@" + new string('b', BookingRequest.EmailMaxLength - 2)));

    [Fact]
    public void Email_OneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(email: "a@" + new string('b', BookingRequest.EmailMaxLength - 1)), "Email", "booking.email.too_long");

    [Fact]
    public void PreferredDate_Today_Passes() =>
        ValidatorAssert.Passes(_validator, Command(preferredDate: Today));

    [Fact]
    public void PreferredDate_Tomorrow_Passes() =>
        ValidatorAssert.Passes(_validator, Command(preferredDate: Today.AddDays(1)));

    [Fact]
    public void PreferredDate_FarFuture_Passes() =>
        ValidatorAssert.Passes(_validator, Command(preferredDate: Today.AddYears(2)));

    [Fact]
    public void PreferredDate_Yesterday_IsInThePast() =>
        ValidatorAssert.Fails(_validator, Command(preferredDate: Today.AddDays(-1)), "PreferredDate", "booking.preferred_date.past");

    [Fact]
    public void PreferredDate_Null_Passes() =>
        ValidatorAssert.Passes(_validator, Command(preferredDate: null));

    [Fact]
    public void PreferredDate_FollowsTheInjectedClock_NotTheSystemClock()
    {
        // A validator built with a clock set two years back must accept a date that is past today.
        var oldClock = FakeClock.At(2024, 1, 1);
        var validator = new CreateBookingRequestValidator(oldClock);

        ValidatorAssert.Passes(validator, Command(preferredDate: new DateOnly(2024, 1, 1)));
        ValidatorAssert.Fails(validator, Command(preferredDate: new DateOnly(2023, 12, 31)), "PreferredDate", "booking.preferred_date.past");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public void ChildrenCount_WithinOneToTwenty_Passes(int count) =>
        ValidatorAssert.Passes(_validator, Command(childrenCount: count));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    public void ChildrenCount_OutsideOneToTwenty_IsOutOfRange(int count) =>
        ValidatorAssert.Fails(_validator, Command(childrenCount: count), "ChildrenCount", "booking.children_count.out_of_range");

    [Fact]
    public void ChildrenCount_Null_Passes() =>
        ValidatorAssert.Passes(_validator, Command(childrenCount: null));

    [Fact]
    public void ChildrenAges_OneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(childrenAges: new string('1', BookingRequest.ChildrenAgesMaxLength + 1)), "ChildrenAges", "booking.children_ages.too_long");

    [Fact]
    public void Message_AtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command(message: new string('m', BookingRequest.MessageMaxLength)));

    [Fact]
    public void Message_OneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(message: new string('m', BookingRequest.MessageMaxLength + 1)), "Message", "booking.message.too_long");

    [Fact]
    public void Language_OutsideTheEnum_IsAnInvalidOption() =>
        ValidatorAssert.Fails(_validator, Command() with { Language = (Language)42 }, "Language", "validation.invalid_option");

    [Fact]
    public void SeveralBrokenFields_AreAllReported()
    {
        var result = _validator.Validate(Command(fullName: string.Empty, phone: "123", email: "nope"));

        Assert.Equal(["FullName", "Phone", "Email"], result.Errors.Select(error => error.PropertyName).Distinct());
    }

    private static CreateBookingRequestCommand Command(
        string fullName = "Parent Name",
        string phone = "0501234567",
        string? email = null,
        DateOnly? preferredDate = null,
        int? childrenCount = null,
        string? childrenAges = null,
        string? message = null) =>
        new(fullName, phone, email, PackageId: null, preferredDate, childrenCount, childrenAges, message, Language.He);
}

/// <summary>The admin-side booking commands and queries: ids are required, enums must be real members.</summary>
public sealed class BookingAdminValidatorsTests
{
    [Fact]
    public void ChangeStatus_ValidCommand_Passes() =>
        ValidatorAssert.Passes(new ChangeBookingStatusValidator(), new ChangeBookingStatusCommand(Guid.CreateVersion7(), BookingStatus.Contacted, Language.He));

    [Fact]
    public void ChangeStatus_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new ChangeBookingStatusValidator(), new ChangeBookingStatusCommand(Guid.Empty, BookingStatus.Contacted, Language.He), "Id", "validation.required");

    [Fact]
    public void ChangeStatus_UnknownStatus_IsAnInvalidOption() =>
        ValidatorAssert.Fails(new ChangeBookingStatusValidator(), new ChangeBookingStatusCommand(Guid.CreateVersion7(), (BookingStatus)99, Language.He), "Status", "validation.invalid_option");

    [Fact]
    public void UpdateNotes_NullNotes_Pass() =>
        ValidatorAssert.Passes(new UpdateBookingNotesValidator(), new UpdateBookingNotesCommand(Guid.CreateVersion7(), null, Language.He));

    [Fact]
    public void UpdateNotes_AtTheLimit_Pass() =>
        ValidatorAssert.Passes(new UpdateBookingNotesValidator(), new UpdateBookingNotesCommand(Guid.CreateVersion7(), new string('n', BookingRequest.AdminNotesMaxLength), Language.He));

    [Fact]
    public void UpdateNotes_OneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(new UpdateBookingNotesValidator(), new UpdateBookingNotesCommand(Guid.CreateVersion7(), new string('n', BookingRequest.AdminNotesMaxLength + 1), Language.He), "AdminNotes", "validation.too_long");

    [Fact]
    public void UpdateNotes_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new UpdateBookingNotesValidator(), new UpdateBookingNotesCommand(Guid.Empty, null, Language.He), "Id", "validation.required");

    [Fact]
    public void GetOne_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new GetBookingRequestValidator(), new GetBookingRequestQuery(Guid.Empty, Language.He), "Id", "validation.required");

    [Fact]
    public void GetOne_RealId_Passes() =>
        ValidatorAssert.Passes(new GetBookingRequestValidator(), new GetBookingRequestQuery(Guid.CreateVersion7(), Language.He));

    [Fact]
    public void GetList_NoStatusFilter_Passes() =>
        ValidatorAssert.Passes(new GetBookingRequestsValidator(), new GetBookingRequestsQuery(null, new Paging(), null, Language.He));

    [Fact]
    public void GetList_RealStatusFilter_Passes() =>
        ValidatorAssert.Passes(new GetBookingRequestsValidator(), new GetBookingRequestsQuery(BookingStatus.Scheduled, new Paging(), null, Language.He));

    [Fact]
    public void GetList_UnknownStatusFilter_IsAnInvalidOption() =>
        ValidatorAssert.Fails(new GetBookingRequestsValidator(), new GetBookingRequestsQuery((BookingStatus)99, new Paging(), null, Language.He), "Status", "validation.invalid_option");
}
