using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Application.Photos.Commands;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Tests.Handlers;

/// <summary>Racheli's explicit approval: publishing needs an active category, hiding also drops the photo from the hero.</summary>
public sealed class SetPhotoPublishedHandlerTests
{
    private readonly FakePhotoRepository _photos = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly FakeSiteSettingsRepository _settings = new(TestData.Settings());
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Publish_InActiveCategory_PublishesAndSavesOnce()
    {
        var category = TestData.Category(isActive: true);
        var photo = TestData.Photo(category);
        Seed(category, photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, Language.He));

        Assert.True(result.IsSuccess);
        Assert.True(photo.IsPublished);
        Assert.True(result.Value.IsPublished);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Publish_InInactiveCategory_FailsWithCategoryInactive()
    {
        var category = TestData.Category(isActive: false);
        var photo = TestData.Photo(category);
        Seed(category, photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, Language.He));

        Assert.True(result.IsFailure);
        Assert.Equal(PhotoErrors.CategoryInactive.Code, result.Error.Code);
        Assert.Equal("photo.category_inactive", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public async Task Publish_InInactiveCategory_LeavesThePhotoHiddenAndSavesNothing()
    {
        var category = TestData.Category(isActive: false);
        var photo = TestData.Photo(category);
        Seed(category, photo);

        await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, Language.He));

        Assert.False(photo.IsPublished);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Publish_UnknownPhoto_FailsWithPhotoNotFound()
    {
        var result = await Handle(new SetPhotoPublishedCommand(Guid.CreateVersion7(), IsPublished: true, Language.He));

        Assert.Equal("photo.not_found", result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Publish_WhenTheCategoryRowIsMissing_FailsWithCategoryNotFound()
    {
        var category = TestData.Category();
        var photo = TestData.Photo(category);
        _photos.Items.Add(photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, Language.He));

        Assert.Equal(CategoryErrors.NotFound.Code, result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Publish_AnAlreadyPublishedPhoto_IsHarmless()
    {
        var category = TestData.Category();
        var photo = TestData.Photo(category, isPublished: true);
        Seed(category, photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, Language.He));

        Assert.True(result.IsSuccess);
        Assert.True(photo.IsPublished);
    }

    [Fact]
    public async Task Unpublish_HidesThePhotoAndRemovesItFromTheHero()
    {
        var category = TestData.Category();
        var hero = TestData.Photo(category, isPublished: true);
        var other = TestData.Photo(category, isPublished: true);
        Seed(category, hero, other);
        _settings.Settings!.SetHeroPhotos([hero.Id, other.Id], new HashSet<Guid> { hero.Id, other.Id });

        var result = await Handle(new SetPhotoPublishedCommand(hero.Id, IsPublished: false, Language.He));

        Assert.True(result.IsSuccess);
        Assert.False(hero.IsPublished);
        Assert.False(result.Value.IsPublished);
        Assert.Equal([other.Id], _settings.Settings.HeroPhotoIds);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Unpublish_WithoutASettingsRow_StillSucceeds()
    {
        var category = TestData.Category();
        var photo = TestData.Photo(category, isPublished: true);
        _photos.Items.Add(photo);
        var handler = new SetPhotoPublishedHandler(_photos, _categories, new FakeSiteSettingsRepository(), _unitOfWork);

        var result = await handler.Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: false, Language.He), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(photo.IsPublished);
    }

    [Fact]
    public async Task Unpublish_DoesNotNeedTheCategoryToBeActive()
    {
        var category = TestData.Category();
        var photo = TestData.Photo(category, isPublished: true);
        category.SetActive(false);
        Seed(category, photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: false, Language.He));

        Assert.True(result.IsSuccess);
        Assert.False(photo.IsPublished);
    }

    [Fact]
    public async Task Unpublish_KeepsTheFeaturedFlag()
    {
        // The entity only clears IsPublished; a featured but hidden photo is simply not served (Photo.IsFeatured docs).
        var category = TestData.Category();
        var photo = TestData.Photo(category, isPublished: true, isFeatured: true);
        Seed(category, photo);

        await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: false, Language.He));

        Assert.True(photo.IsFeatured);
        Assert.False(photo.IsPublished);
    }

    [Theory]
    [InlineData(Language.He, "Alt He")]
    [InlineData(Language.En, "Alt En")]
    public async Task Handle_ReturnsTheDtoInTheRequestedLanguage(Language language, string expectedAlt)
    {
        var category = TestData.Category();
        var photo = TestData.Photo(category);
        Seed(category, photo);

        var result = await Handle(new SetPhotoPublishedCommand(photo.Id, IsPublished: true, language));

        PhotoDto dto = result.Value;
        Assert.Equal(expectedAlt, dto.Alt);
        Assert.Equal(photo.Id, dto.Id);
    }

    private void Seed(Category category, params Photo[] photos)
    {
        _categories.Items.Add(category);
        _photos.Items.AddRange(photos);
    }

    private Task<Result<PhotoDto>> Handle(SetPhotoPublishedCommand command) =>
        new SetPhotoPublishedHandler(_photos, _categories, _settings, _unitOfWork).Handle(command, CancellationToken.None);
}
