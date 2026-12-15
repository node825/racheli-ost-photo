using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests.BookingRequests;

/// <summary>
/// The booking life cycle: New, Contacted, Scheduled, Completed in that order, Cancelled from every state but
/// Completed. Plus the creation guards and the admin notes.
/// </summary>
public class BookingRequestTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);

    /// <summary>The six transitions the state machine allows. Everything else is illegal.</summary>
    private static readonly (BookingStatus From, BookingStatus To)[] LegalPairs =
    [
        (BookingStatus.New, BookingStatus.Contacted),
        (BookingStatus.Contacted, BookingStatus.Scheduled),
        (BookingStatus.Scheduled, BookingStatus.Completed),
        (BookingStatus.New, BookingStatus.Cancelled),
        (BookingStatus.Contacted, BookingStatus.Cancelled),
        (BookingStatus.Scheduled, BookingStatus.Cancelled),
    ];

    public static TheoryData<BookingStatus, BookingStatus> LegalTransitions
    {
        get
        {
            var data = new TheoryData<BookingStatus, BookingStatus>();
            foreach (var (from, to) in LegalPairs)
            {
                data.Add(from, to);
            }

            return data;
        }
    }

    /// <summary>Every (from, to) pair of the five statuses that is not in <see cref="LegalPairs"/>: 19 of 25.</summary>
    public static TheoryData<BookingStatus, BookingStatus> IllegalTransitions
    {
        get
        {
            var data = new TheoryData<BookingStatus, BookingStatus>();
            foreach (var from in Enum.GetValues<BookingStatus>())
            {
                foreach (var to in Enum.GetValues<BookingStatus>())
                {
                    if (!LegalPairs.Contains((from, to)))
                    {
                        data.Add(from, to);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(LegalTransitions))]
    public void CanTransition_LegalPair_ReturnsTrue(BookingStatus from, BookingStatus to)
    {
        Assert.True(BookingRequest.CanTransition(from, to));
    }

    [Theory]
    [MemberData(nameof(IllegalTransitions))]
    public void CanTransition_IllegalPair_ReturnsFalse(BookingStatus from, BookingStatus to)
    {
        Assert.False(BookingRequest.CanTransition(from, to));
    }

    [Fact]
    public void CanTransition_ExactlySixOfTheTwentyFivePairsAreLegal()
    {
        var statuses = Enum.GetValues<BookingStatus>();

        var legal = statuses
            .SelectMany(from => statuses.Select(to => (from, to)))
            .Count(pair => BookingRequest.CanTransition(pair.from, pair.to));

        Assert.Equal(6, legal);
        Assert.Equal(25, statuses.Length * statuses.Length);
    }

    [Fact]
    public void ChangeStatus_FullHappyPath_WalksNewContactedScheduledCompleted()
    {
        var request = NewRequest();

        Assert.True(request.ChangeStatus(BookingStatus.Contacted, Now).IsSuccess);
        Assert.True(request.ChangeStatus(BookingStatus.Scheduled, Now.AddDays(1)).IsSuccess);
        Assert.True(request.ChangeStatus(BookingStatus.Completed, Now.AddDays(2)).IsSuccess);

        Assert.Equal(BookingStatus.Completed, request.Status);
    }

    [Fact]
    public void ChangeStatus_IllegalTransition_FailsWithConflictAndLeavesTheStatus()
    {
        var request = NewRequest();

        var result = request.ChangeStatus(BookingStatus.Completed, Now);

        Assert.True(result.IsFailure);
        Assert.Equal("booking.invalid_transition", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(BookingStatus.New, request.Status);
    }

    [Fact]
    public void ChangeStatus_ToContacted_StampsContactedAtOnly()
    {
        var request = NewRequest();

        request.ChangeStatus(BookingStatus.Contacted, Now);

        Assert.Equal(Now, request.ContactedAt);
        Assert.Null(request.ScheduledAt);
    }

    [Fact]
    public void ChangeStatus_ToScheduled_StampsScheduledAtAndKeepsContactedAt()
    {
        var request = NewRequest();
        var later = Now.AddDays(3);

        request.ChangeStatus(BookingStatus.Contacted, Now);
        request.ChangeStatus(BookingStatus.Scheduled, later);

        Assert.Equal(Now, request.ContactedAt);
        Assert.Equal(later, request.ScheduledAt);
    }

    [Fact]
    public void ChangeStatus_ToCancelled_StampsNothing()
    {
        var request = NewRequest();

        var result = request.ChangeStatus(BookingStatus.Cancelled, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(BookingStatus.Cancelled, request.Status);
        Assert.Null(request.ContactedAt);
        Assert.Null(request.ScheduledAt);
    }

    [Fact]
    public void ChangeStatus_CancelledRequest_CannotMoveAnywhere()
    {
        var request = NewRequest();
        request.ChangeStatus(BookingStatus.Cancelled, Now);

        foreach (var next in Enum.GetValues<BookingStatus>())
        {
            Assert.True(request.ChangeStatus(next, Now).IsFailure);
        }

        Assert.Equal(BookingStatus.Cancelled, request.Status);
    }

    [Fact]
    public void AllowedTransitions_FromNew_AreContactedAndCancelled()
    {
        var request = NewRequest();

        Assert.Equal([BookingStatus.Contacted, BookingStatus.Cancelled], request.AllowedTransitions);
    }

    [Fact]
    public void AllowedTransitions_FromScheduled_AreCompletedAndCancelled()
    {
        var request = NewRequest();
        request.ChangeStatus(BookingStatus.Contacted, Now);
        request.ChangeStatus(BookingStatus.Scheduled, Now);

        Assert.Equal([BookingStatus.Completed, BookingStatus.Cancelled], request.AllowedTransitions);
    }

    [Fact]
    public void AllowedTransitions_FromCompletedOrCancelled_AreEmpty()
    {
        var completed = NewRequest();
        completed.ChangeStatus(BookingStatus.Contacted, Now);
        completed.ChangeStatus(BookingStatus.Scheduled, Now);
        completed.ChangeStatus(BookingStatus.Completed, Now);

        var cancelled = NewRequest();
        cancelled.ChangeStatus(BookingStatus.Cancelled, Now);

        Assert.Empty(completed.AllowedTransitions);
        Assert.Empty(cancelled.AllowedTransitions);
    }

    [Fact]
    public void Create_StartsAsNew_WithTrimmedTextAndNoTimestamps()
    {
        var request = BookingRequest.Create(
            "RO-1042",
            "  Dana Levi  ",
            " 0501234567 ",
            "  dana@example.com ",
            packageId: null,
            preferredDate: new DateOnly(2026, 12, 1),
            childrenCount: 2,
            childrenAges: " 3, 5 ",
            message: "   ",
            Language.He);

        Assert.Equal(BookingStatus.New, request.Status);
        Assert.Equal("Dana Levi", request.FullName);
        Assert.Equal("0501234567", request.Phone);
        Assert.Equal("dana@example.com", request.Email);
        Assert.Equal("3, 5", request.ChildrenAges);
        Assert.Null(request.Message);
        Assert.Null(request.AdminNotes);
        Assert.Null(request.ContactedAt);
        Assert.Null(request.ScheduledAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingPhone_Throws(string? phone)
    {
        Assert.Throws<DomainException>(() => Create(phone: phone!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_MissingFullName_Throws(string? fullName)
    {
        Assert.Throws<DomainException>(() => Create(fullName: fullName!));
    }

    [Fact]
    public void Create_PhoneLongerThanTwentyCharacters_Throws()
    {
        Assert.Throws<DomainException>(() => Create(phone: new string('5', BookingRequest.PhoneMaxLength + 1)));
    }

    [Fact]
    public void Create_NegativeChildrenCount_Throws()
    {
        Assert.Throws<DomainException>(() => Create(childrenCount: -1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("RO-1234567890")]
    public void Create_EmptyOrOverlongReferenceCode_Throws(string referenceCode)
    {
        Assert.Throws<DomainException>(() => Create(referenceCode: referenceCode));
    }

    [Fact]
    public void FormatReferenceCode_PrefixesTheNumber()
    {
        Assert.Equal("RO-1042", BookingRequest.FormatReferenceCode(1042));
        Assert.StartsWith(BookingRequest.ReferenceCodePrefix, BookingRequest.FormatReferenceCode(1), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-7)]
    public void FormatReferenceCode_NonPositiveNumber_Throws(int number)
    {
        Assert.Throws<DomainException>(() => BookingRequest.FormatReferenceCode(number));
    }

    [Fact]
    public void UpdateAdminNotes_TrimsText_AndStoresBlankAsNull()
    {
        var request = NewRequest();

        request.UpdateAdminNotes("  call back on Sunday  ");
        Assert.Equal("call back on Sunday", request.AdminNotes);

        request.UpdateAdminNotes("   ");
        Assert.Null(request.AdminNotes);
    }

    [Fact]
    public void UpdateAdminNotes_LongerThanTheLimit_Throws()
    {
        var request = NewRequest();

        Assert.Throws<DomainException>(() => request.UpdateAdminNotes(new string('x', BookingRequest.AdminNotesMaxLength + 1)));
        Assert.Null(request.AdminNotes);
    }

    private static BookingRequest NewRequest() => Create();

    private static BookingRequest Create(
        string referenceCode = "RO-1",
        string fullName = "Dana Levi",
        string phone = "0501234567",
        int? childrenCount = 1) =>
        BookingRequest.Create(
            referenceCode,
            fullName,
            phone,
            email: null,
            packageId: null,
            preferredDate: null,
            childrenCount,
            childrenAges: null,
            message: null,
            Language.He);
}
