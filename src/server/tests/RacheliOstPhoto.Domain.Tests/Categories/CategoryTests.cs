using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests.Categories;

/// <summary>Slug rules and immutability, the delete guard, the active/listed flags and the cover photo.</summary>
public class CategoryTests
{
    [Fact]
    public void Create_ValidSlug_SucceedsAndIsActiveAndListedByDefault()
    {
        var result = Category.Create("first-birthday", "  name he ", " name en ", "  desc he ", "", 2);

        Assert.True(result.IsSuccess);
        var category = result.Value;
        Assert.Equal("first-birthday", category.Slug);
        Assert.Equal("name he", category.NameHe);
        Assert.Equal("name en", category.NameEn);
        Assert.Equal("desc he", category.DescriptionHe);
        Assert.Equal(string.Empty, category.DescriptionEn);
        Assert.Equal(2, category.SortOrder);
        Assert.True(category.IsActive);
        Assert.True(category.IsListed);
        Assert.Null(category.CoverPhotoId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Outdoor")]
    [InlineData("first birthday")]
    [InlineData("-outdoor")]
    [InlineData("outdoor-")]
    [InlineData("first--birthday")]
    [InlineData("outdoor_2")]
    [InlineData("studio.photos")]
    public void Create_InvalidSlug_FailsWithValidationError(string? slug)
    {
        var result = Category.Create(slug!, "name he", "name en", "", "", 0);

        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.InvalidSlug, result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void Create_SlugAtTheLengthLimit_Succeeds_OneMoreFails()
    {
        var atLimit = new string('a', Slugs.MaxLength);
        var tooLong = new string('a', Slugs.MaxLength + 1);

        Assert.True(Category.Create(atLimit, "he", "en", "", "", 0).IsSuccess);
        Assert.True(Category.Create(tooLong, "he", "en", "", "", 0).IsFailure);
    }

    [Fact]
    public void Create_EmptyName_IsABugAndThrows()
    {
        Assert.Throws<DomainException>(() => Category.Create("outdoor", "", "name en", "", "", 0));
        Assert.Throws<DomainException>(() => Category.Create("outdoor", "name he", "  ", "", "", 0));
    }

    [Fact]
    public void Create_NegativeSortOrder_Throws()
    {
        Assert.Throws<DomainException>(() => Category.Create("outdoor", "he", "en", "", "", -1));
    }

    [Fact]
    public void Slug_HasNoPublicSetterAndNoMethodChangesIt()
    {
        var setter = typeof(Category).GetProperty(nameof(Category.Slug))!.SetMethod;
        var mutators = typeof(Category)
            .GetMethods()
            .Where(method => method.GetParameters().Any(parameter => parameter.Name is "slug"))
            .Select(method => method.Name)
            .ToList();

        Assert.NotNull(setter);
        Assert.False(setter.IsPublic);
        Assert.Equal(["Create"], mutators);
    }

    [Fact]
    public void Update_ChangesNamesAndDescriptions_LeavesTheSlug()
    {
        var category = NewCategory();

        category.Update(" new he ", " new en ", " about he ", "   ");

        Assert.Equal("outdoor", category.Slug);
        Assert.Equal("new he", category.NameHe);
        Assert.Equal("new en", category.NameEn);
        Assert.Equal("about he", category.DescriptionHe);
        Assert.Equal(string.Empty, category.DescriptionEn);
    }

    [Fact]
    public void Update_EmptyName_Throws()
    {
        var category = NewCategory();

        Assert.Throws<DomainException>(() => category.Update("", "en", "", ""));
        Assert.Equal("name he", category.NameHe);
    }

    [Fact]
    public void EnsureCanBeDeleted_NoPublishedPhotos_Succeeds()
    {
        Assert.True(Category.EnsureCanBeDeleted(0).IsSuccess);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(25)]
    public void EnsureCanBeDeleted_WithPublishedPhotos_FailsWithConflict(int publishedPhotoCount)
    {
        var result = Category.EnsureCanBeDeleted(publishedPhotoCount);

        Assert.True(result.IsFailure);
        Assert.Equal(CategoryErrors.HasPublishedPhotos, result.Error);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public void EnsureCanBeDeleted_NegativeCount_IsABugAndThrows()
    {
        Assert.Throws<DomainException>(() => Category.EnsureCanBeDeleted(-1));
    }

    [Fact]
    public void SetActive_DoesNotTouchIsListed()
    {
        var category = NewCategory();

        category.SetActive(false);

        Assert.False(category.IsActive);
        Assert.True(category.IsListed);
    }

    [Fact]
    public void SetListed_DoesNotTouchIsActive()
    {
        var category = NewCategory();

        category.SetListed(false);

        Assert.False(category.IsListed);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Create_ActiveButUnlisted_IsAllowed()
    {
        var category = Category.Create("about", "he", "en", "", "", 0, isActive: true, isListed: false).Value;

        Assert.True(category.IsActive);
        Assert.False(category.IsListed);
    }

    [Fact]
    public void SetCoverPhoto_SetsAndClearsTheCover()
    {
        var category = NewCategory();
        var photoId = Guid.NewGuid();

        category.SetCoverPhoto(photoId);
        Assert.Equal(photoId, category.CoverPhotoId);

        category.SetCoverPhoto(null);
        Assert.Null(category.CoverPhotoId);
    }

    [Fact]
    public void SetSortOrder_RejectsNegative()
    {
        var category = NewCategory();

        category.SetSortOrder(7);
        Assert.Equal(7, category.SortOrder);

        Assert.Throws<DomainException>(() => category.SetSortOrder(-1));
        Assert.Equal(7, category.SortOrder);
    }

    private static Category NewCategory() =>
        Category.Create("outdoor", "name he", "name en", "", "", 0).Value;
}
