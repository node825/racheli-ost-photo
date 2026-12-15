using RacheliOstPhoto.Application.Common.Contact;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.BookingRequests;

/// <summary>A booking request as the admin sees it, including the WhatsApp deep link and the legal next statuses.</summary>
public sealed record BookingRequestDto(
    Guid Id,
    string ReferenceCode,
    string FullName,
    string Phone,
    string WhatsAppLink,
    string? Email,
    Guid? PackageId,
    string? PackageName,
    DateOnly? PreferredDate,
    int? ChildrenCount,
    string? ChildrenAges,
    string? Message,
    Language Language,
    BookingStatus Status,
    IReadOnlyList<BookingStatus> AllowedTransitions,
    string? AdminNotes,
    DateTime CreatedAt,
    DateTime? ContactedAt,
    DateTime? ScheduledAt);

internal static class BookingRequestMappings
{
    public static BookingRequestDto ToDto(this BookingRequest request, string? packageName) =>
        new(
            request.Id,
            request.ReferenceCode,
            request.FullName,
            request.Phone,
            WhatsAppLinks.For(request.Phone),
            request.Email,
            request.PackageId,
            packageName,
            request.PreferredDate,
            request.ChildrenCount,
            request.ChildrenAges,
            request.Message,
            request.Language,
            request.Status,
            request.AllowedTransitions,
            request.AdminNotes,
            request.CreatedAt,
            request.ContactedAt,
            request.ScheduledAt);
}
