using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;
using SiteSettingsEntity = RacheliOstPhoto.Domain.SiteSettings.SiteSettings;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>Valid entities with sensible defaults, so a test only spells out what it is about.</summary>
internal static class TestData
{
    public static Category Category(string slug = "outdoor", bool isActive = true)
    {
        var created = Domain.Categories.Category.Create(slug, "Outdoor He", "Outdoor", "Desc He", "Desc En", 0, isActive);
        return created.Value;
    }

    public static Photo Photo(Category category, bool isPublished = false, bool isFeatured = false, int sortOrder = 0)
    {
        var photo = Domain.Photos.Photo.Create(
            Guid.CreateVersion7(),
            "IMG_0001.jpg",
            1600,
            1067,
            250_000,
            "Alt He",
            "Alt En",
            category.Id,
            sortOrder,
            takenAt: null,
            "#C94C73");

        if (isPublished)
        {
            photo.Publish(category);
        }

        photo.SetFeatured(isFeatured);
        return photo;
    }

    public static Package Package(string slug = "outdoor-session", bool isActive = true)
    {
        var created = Domain.Packages.Package.Create(slug, "Package He", "Package En", "Desc He", "Desc En", 950m, 60, 20, 0);
        created.Value.SetActive(isActive);
        return created.Value;
    }

    public static BookingRequest Booking(Guid? packageId = null, BookingStatus status = BookingStatus.New)
    {
        var booking = BookingRequest.Create(
            "RO-1001",
            "Parent Name",
            "0501234567",
            "parent@example.com",
            packageId,
            preferredDate: null,
            childrenCount: 1,
            childrenAges: "3",
            message: null,
            Language.He);

        // Walk the state machine to the requested status; tests then start from a known point.
        var now = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
        foreach (var step in PathTo(status))
        {
            booking.ChangeStatus(step, now);
        }

        return booking;
    }

    public static SiteSettingsEntity Settings(string email = "racheli@example.com") =>
        SiteSettingsEntity.Create(SettingsContent(email: email));

    public static SiteSettingsContent SettingsContent(string nameHe = "Racheli He", string nameEn = "Racheli", string email = "racheli@example.com") =>
        new(
            nameHe,
            nameEn,
            "Tagline He",
            "Tagline En",
            "About He",
            "About En",
            "0534199158",
            "972534199158",
            email,
            "racheli.ost",
            "Area He",
            "Area En");

    private static IEnumerable<BookingStatus> PathTo(BookingStatus status) =>
        status switch
        {
            BookingStatus.New => [],
            BookingStatus.Contacted => [BookingStatus.Contacted],
            BookingStatus.Scheduled => [BookingStatus.Contacted, BookingStatus.Scheduled],
            BookingStatus.Completed => [BookingStatus.Contacted, BookingStatus.Scheduled, BookingStatus.Completed],
            BookingStatus.Cancelled => [BookingStatus.Cancelled],
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
}
