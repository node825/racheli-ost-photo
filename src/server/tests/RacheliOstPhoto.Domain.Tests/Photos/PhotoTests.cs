using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Domain.Tests.Photos;

/// <summary>Every photo starts unpublished, and publishing needs an active category.</summary>
public class PhotoTests
{
    [Fact]
    public void Create_StartsUnpublishedAndNotFeatured()
    {
        var photo = NewPhoto(NewCategory());

        Assert.False(photo.IsPublished);
        Assert.False(photo.IsFeatured);
    }

    [Fact]
    public void Create_StoresDimensionsAndTrimmedAltTexts()
    {
        var category = NewCategory();
        var storageKey = Guid.NewGuid();

        var photo = Photo.Create(storageKey, " 0042.jpg ", 1600, 1067, 250_000, "  alt he  ", "  alt en ", category.Id, 3, new DateOnly(2026, 5, 1), "#C94C73");

        Assert.Equal(storageKey, photo.StorageKey);
        Assert.Equal("0042.jpg", photo.OriginalFileName);
        Assert.Equal(1600, photo.Width);
        Assert.Equal(1067, photo.Height);
        Assert.Equal("alt he", photo.AltHe);
        Assert.Equal("alt en", photo.AltEn);
        Assert.Equal(category.Id, photo.CategoryId);
        Assert.Equal(3, photo.SortOrder);
        Assert.Equal(new DateOnly(2026, 5, 1), photo.TakenAt);
    }

    [Fact]
    public void Create_EmptyAltText_IsAllowedAndStoredAsEmptyString()
    {
        var photo = NewPhoto(NewCategory(), altHe: "", altEn: "   ");

        Assert.Equal(string.Empty, photo.AltHe);
        Assert.Equal(string.Empty, photo.AltEn);
    }

    [Fact]
    public void Create_NegativeSortOrder_Throws()
    {
        Assert.Throws<DomainException>(() => NewPhoto(NewCategory(), sortOrder: -1));
    }

    [Fact]
    public void Create_NormalisesTheDominantColourToUpperCase()
    {
        var photo = NewPhoto(NewCategory(), colorHex: "#c94c73");

        Assert.Equal("#C94C73", photo.DominantColorHex);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C94C73")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData("#C94C73 ")]
    public void Create_InvalidColour_Throws(string? colorHex)
    {
        Assert.Throws<DomainException>(() => NewPhoto(NewCategory(), colorHex: colorHex!));
    }

    [Theory]
    [InlineData(0, 100, 100)]
    [InlineData(100, 0, 100)]
    [InlineData(100, 100, 0)]
    public void Create_NonPositiveDimensionOrSize_Throws(int width, int height, long sizeBytes)
    {
        var category = NewCategory();

        Assert.Throws<DomainException>(() =>
            Photo.Create(Guid.NewGuid(), null, width, height, sizeBytes, "", "", category.Id, 0, null, "#EEE3E0"));
    }

    [Fact]
    public void Create_EmptyStorageKeyOrCategory_Throws()
    {
        var category = NewCategory();

        Assert.Throws<DomainException>(() =>
            Photo.Create(Guid.Empty, null, 100, 100, 100, "", "", category.Id, 0, null, "#EEE3E0"));
        Assert.Throws<DomainException>(() =>
            Photo.Create(Guid.NewGuid(), null, 100, 100, 100, "", "", Guid.Empty, 0, null, "#EEE3E0"));
    }

    [Fact]
    public void Publish_ActiveCategory_Succeeds()
    {
        var category = NewCategory();
        var photo = NewPhoto(category);

        var result = photo.Publish(category);

        Assert.True(result.IsSuccess);
        Assert.True(photo.IsPublished);
    }

    [Fact]
    public void Publish_InactiveCategory_FailsAndStaysUnpublished()
    {
        var category = NewCategory(isActive: false);
        var photo = NewPhoto(category);

        var result = photo.Publish(category);

        Assert.True(result.IsFailure);
        Assert.Equal(PhotoErrors.CategoryInactive, result.Error);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.False(photo.IsPublished);
    }

    [Fact]
    public void Publish_SomeOtherCategory_IsABugAndThrows()
    {
        var photo = NewPhoto(NewCategory());
        var other = NewCategory(slug: "other");

        Assert.Throws<DomainException>(() => photo.Publish(other));
        Assert.Throws<ArgumentNullException>(() => photo.Publish(null!));
    }

    [Fact]
    public void Unpublish_ClearsThePublishedFlag()
    {
        var category = NewCategory();
        var photo = NewPhoto(category);
        photo.Publish(category);

        photo.Unpublish();

        Assert.False(photo.IsPublished);
    }

    [Fact]
    public void SetFeatured_TogglesTheFlag()
    {
        var photo = NewPhoto(NewCategory());

        photo.SetFeatured(true);
        Assert.True(photo.IsFeatured);

        photo.SetFeatured(false);
        Assert.False(photo.IsFeatured);
    }

    [Fact]
    public void UpdateDetails_PublishedPhotoToInactiveCategory_FailsAndChangesNothing()
    {
        var category = NewCategory();
        var inactive = NewCategory(slug: "archive", isActive: false);
        var photo = NewPhoto(category, altHe: "before", altEn: "before");
        photo.Publish(category);

        var result = photo.UpdateDetails("after", "after", inactive, new DateOnly(2026, 1, 1));

        Assert.True(result.IsFailure);
        Assert.Equal(PhotoErrors.CategoryInactive, result.Error);
        Assert.Equal(category.Id, photo.CategoryId);
        Assert.Equal("before", photo.AltHe);
        Assert.Null(photo.TakenAt);
    }

    [Fact]
    public void UpdateDetails_UnpublishedPhotoToInactiveCategory_Succeeds()
    {
        var inactive = NewCategory(slug: "archive", isActive: false);
        var photo = NewPhoto(NewCategory());

        var result = photo.UpdateDetails("alt", "alt", inactive, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(inactive.Id, photo.CategoryId);
    }

    [Fact]
    public void UpdateDetails_ActiveCategory_UpdatesAltTextsCategoryAndDate()
    {
        var category = NewCategory();
        var target = NewCategory(slug: "studio");
        var photo = NewPhoto(category);
        photo.Publish(category);

        var result = photo.UpdateDetails("  new he ", " new en  ", target, new DateOnly(2026, 2, 2));

        Assert.True(result.IsSuccess);
        Assert.Equal("new he", photo.AltHe);
        Assert.Equal("new en", photo.AltEn);
        Assert.Equal(target.Id, photo.CategoryId);
        Assert.Equal(new DateOnly(2026, 2, 2), photo.TakenAt);
        Assert.True(photo.IsPublished);
    }

    [Fact]
    public void SetSortOrder_AcceptsZero_RejectsNegative()
    {
        var photo = NewPhoto(NewCategory(), sortOrder: 5);

        photo.SetSortOrder(0);
        Assert.Equal(0, photo.SortOrder);

        Assert.Throws<DomainException>(() => photo.SetSortOrder(-1));
        Assert.Equal(0, photo.SortOrder);
    }

    private static Category NewCategory(string slug = "outdoor", bool isActive = true) =>
        Category.Create(slug, "name he", "name en", "", "", 0, isActive).Value;

    private static Photo NewPhoto(
        Category category,
        string altHe = "alt he",
        string altEn = "alt en",
        int sortOrder = 0,
        string colorHex = "#EEE3E0") =>
        Photo.Create(Guid.NewGuid(), null, 1600, 1067, 250_000, altHe, altEn, category.Id, sortOrder, null, colorHex);
}
