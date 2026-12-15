using System.Globalization;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.BookingRequests;

/// <summary>
/// A parent's request for a session, sent from the public booking form. Personal fields are never written to logs.
/// </summary>
public sealed class BookingRequest : Entity
{
    public const string ReferenceCodePrefix = "RO-";
    public const int ReferenceCodeMaxLength = 12;
    public const int FullNameMaxLength = 100;
    public const int PhoneMaxLength = 20;
    public const int EmailMaxLength = 200;
    public const int ChildrenAgesMaxLength = 100;
    public const int MessageMaxLength = 2000;
    public const int AdminNotesMaxLength = 4000;

    private BookingRequest()
    {
        // EF Core materialisation.
    }

    private BookingRequest(
        string referenceCode,
        string fullName,
        string phone,
        string? email,
        Guid? packageId,
        DateOnly? preferredDate,
        int? childrenCount,
        string? childrenAges,
        string? message,
        Language language)
    {
        ReferenceCode = referenceCode;
        FullName = fullName;
        Phone = phone;
        Email = email;
        PackageId = packageId;
        PreferredDate = preferredDate;
        ChildrenCount = childrenCount;
        ChildrenAges = childrenAges;
        Message = message;
        Language = language;
        Status = BookingStatus.New;
    }

    /// <summary>Human-friendly code such as <c>RO-1042</c>, shown to the parent on the thank-you screen.</summary>
    public string ReferenceCode { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public Guid? PackageId { get; private set; }

    public DateOnly? PreferredDate { get; private set; }

    public int? ChildrenCount { get; private set; }

    public string? ChildrenAges { get; private set; }

    public string? Message { get; private set; }

    /// <summary>The language the parent used, so Racheli answers in the same one.</summary>
    public Language Language { get; private set; }

    public BookingStatus Status { get; private set; }

    public string? AdminNotes { get; private set; }

    public DateTime? ContactedAt { get; private set; }

    public DateTime? ScheduledAt { get; private set; }

    /// <summary>The statuses this request may move to from its current one.</summary>
    public IReadOnlyList<BookingStatus> AllowedTransitions =>
        Enum.GetValues<BookingStatus>().Where(next => CanTransition(Status, next)).ToArray();

    public static string FormatReferenceCode(int number) =>
        ReferenceCodePrefix + Ensure.Positive(number, nameof(number)).ToString(CultureInfo.InvariantCulture);

    public static bool CanTransition(BookingStatus from, BookingStatus to) =>
        (from, to) switch
        {
            (BookingStatus.New, BookingStatus.Contacted) => true,
            (BookingStatus.Contacted, BookingStatus.Scheduled) => true,
            (BookingStatus.Scheduled, BookingStatus.Completed) => true,
            (BookingStatus.Completed, _) => false,
            (BookingStatus.Cancelled, _) => false,
            (_, BookingStatus.Cancelled) => true,
            _ => false,
        };

    public static BookingRequest Create(
        string referenceCode,
        string fullName,
        string phone,
        string? email,
        Guid? packageId,
        DateOnly? preferredDate,
        int? childrenCount,
        string? childrenAges,
        string? message,
        Language language)
    {
        if (childrenCount is < 0)
        {
            throw new DomainException("childrenCount must not be negative.");
        }

        return new BookingRequest(
            Ensure.NotEmpty(referenceCode, nameof(referenceCode), ReferenceCodeMaxLength),
            Ensure.NotEmpty(fullName, nameof(fullName), FullNameMaxLength),
            Ensure.NotEmpty(phone, nameof(phone), PhoneMaxLength),
            Ensure.OptionalText(email, nameof(email), EmailMaxLength),
            packageId,
            preferredDate,
            childrenCount,
            Ensure.OptionalText(childrenAges, nameof(childrenAges), ChildrenAgesMaxLength),
            Ensure.OptionalText(message, nameof(message), MessageMaxLength),
            language);
    }

    /// <summary>Moves to <paramref name="next"/> if the state machine allows it; records contact and schedule times.</summary>
    public Result ChangeStatus(BookingStatus next, DateTime nowUtc)
    {
        if (!CanTransition(Status, next))
        {
            return Result.Failure(BookingRequestErrors.InvalidTransition(Status, next));
        }

        Status = next;

        if (next == BookingStatus.Contacted)
        {
            ContactedAt ??= nowUtc;
        }
        else if (next == BookingStatus.Scheduled)
        {
            ScheduledAt ??= nowUtc;
        }

        return Result.Success();
    }

    public void UpdateAdminNotes(string? notes) =>
        AdminNotes = Ensure.OptionalText(notes, nameof(notes), AdminNotesMaxLength);
}
