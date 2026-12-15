using RacheliOstPhoto.Application.SiteSettings;
using RacheliOstPhoto.Application.SiteSettings.Commands;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Tests.Handlers;

/// <summary>The "Site settings" tab: texts are replaced, and the hero may only hold two to four published photos.</summary>
public sealed class UpdateSiteSettingsHandlerTests
{
    private readonly Category _category = TestData.Category();
    private readonly FakePhotoRepository _photos = new();
    private readonly FakeSiteSettingsRepository _settings = new(TestData.Settings());
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Handle_PublishedHeroPhotos_AreStoredInTheGivenOrder()
    {
        var first = Published();
        var second = Published();

        var result = await Handle(Command(second.Id, first.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal([second.Id, first.Id], _settings.Settings!.HeroPhotoIds);
        Assert.Equal([second.Id, first.Id], result.Value.HeroPhotoIds);
        Assert.Equal([second.Id, first.Id], result.Value.HeroPhotos.Select(photo => photo.Id));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_AnUnpublishedHeroPhoto_FailsAndSavesNothing()
    {
        var published = Published();
        var hidden = TestData.Photo(_category, isPublished: false);
        _photos.Items.Add(hidden);

        var result = await Handle(Command(published.Id, hidden.Id));

        Assert.True(result.IsFailure);
        Assert.Equal("settings.hero.photo_unpublished", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_AnUnknownHeroPhotoId_IsRefusedLikeAnUnpublishedOne()
    {
        var published = Published();

        var result = await Handle(Command(published.Id, Guid.CreateVersion7()));

        Assert.Equal("settings.hero.photo_unpublished", result.Error.Code);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task Handle_WrongHeroCount_FailsWithCountInvalid(int count)
    {
        var ids = Enumerable.Range(0, count).Select(_ => Published().Id).ToArray();

        var result = await Handle(Command(ids));

        Assert.Equal("settings.hero.count_invalid", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task Handle_TwoToFourPublishedHeroPhotos_AreAccepted(int count)
    {
        var ids = Enumerable.Range(0, count).Select(_ => Published().Id).ToArray();

        var result = await Handle(Command(ids));

        Assert.True(result.IsSuccess);
        Assert.Equal(ids, _settings.Settings!.HeroPhotoIds);
    }

    [Fact]
    public async Task Handle_AnEmptyHeroList_ClearsTheHero()
    {
        var first = Published();
        var second = Published();
        await Handle(Command(first.Id, second.Id));

        var result = await Handle(Command());

        Assert.True(result.IsSuccess);
        Assert.Empty(_settings.Settings!.HeroPhotoIds);
        Assert.Empty(result.Value.HeroPhotos);
    }

    [Fact]
    public async Task Handle_DuplicateHeroIds_CollapseIntoOne()
    {
        var first = Published();
        var second = Published();

        var result = await Handle(Command(first.Id, first.Id, second.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal([first.Id, second.Id], _settings.Settings!.HeroPhotoIds);
    }

    [Fact]
    public async Task Handle_HeroFailure_LeavesThePreviousHeroInPlace()
    {
        var first = Published();
        var second = Published();
        await Handle(Command(first.Id, second.Id));
        var hidden = TestData.Photo(_category);
        _photos.Items.Add(hidden);

        await Handle(Command(first.Id, hidden.Id));

        Assert.Equal([first.Id, second.Id], _settings.Settings!.HeroPhotoIds);
    }

    [Fact]
    public async Task Handle_ReplacesTheTextsAndContactDetails()
    {
        var command = Command() with
        {
            PhotographerNameHe = "New He",
            PhotographerNameEn = "New En",
            Phone = "0521111111",
            WhatsAppNumber = "972521111111",
            Email = "new@example.com",
            Instagram = "new.handle",
        };

        var result = await Handle(command);

        Assert.True(result.IsSuccess);
        var settings = _settings.Settings!;
        Assert.Equal("New He", settings.PhotographerNameHe);
        Assert.Equal("New En", settings.PhotographerNameEn);
        Assert.Equal("0521111111", settings.Phone);
        Assert.Equal("972521111111", settings.WhatsAppNumber);
        Assert.Equal("new@example.com", settings.Email);
        Assert.Equal("new.handle", settings.Instagram);
    }

    [Theory]
    [InlineData(Language.He, "New He")]
    [InlineData(Language.En, "New En")]
    public async Task Handle_ReturnsTheDtoResolvedForTheRequestedLanguage(Language language, string expectedName)
    {
        var command = Command() with { PhotographerNameHe = "New He", PhotographerNameEn = "New En", Language = language };

        var result = await Handle(command);

        SiteSettingsDto dto = result.Value;
        Assert.Equal(expectedName, dto.PhotographerName);
        Assert.Equal("New He", dto.PhotographerNameHe);
        Assert.Equal("New En", dto.PhotographerNameEn);
    }

    [Fact]
    public async Task Handle_APublishedBackgroundPhoto_IsStoredAndReturned()
    {
        var background = Published();

        var result = await Handle(Command() with { BackgroundPhotoId = background.Id });

        Assert.True(result.IsSuccess);
        Assert.Equal(background.Id, _settings.Settings!.BackgroundPhotoId);
        Assert.Equal(background.Id, result.Value.BackgroundPhotoId);
        Assert.Equal(background.Id, result.Value.BackgroundPhoto?.Id);
    }

    [Fact]
    public async Task Handle_AnUnpublishedBackgroundPhoto_FailsAndSavesNothing()
    {
        var hidden = TestData.Photo(_category, isPublished: false);
        _photos.Items.Add(hidden);

        var result = await Handle(Command() with { BackgroundPhotoId = hidden.Id });

        Assert.Equal("settings.background.photo_unpublished", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WithoutASettingsRow_FailsWithNotFound()
    {
        var handler = new UpdateSiteSettingsHandler(new FakeSiteSettingsRepository(), _photos, _unitOfWork);

        var result = await handler.Handle(Command(), CancellationToken.None);

        Assert.Equal("settings.not_found", result.Error.Code);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private static UpdateSiteSettingsCommand Command(params Guid[] heroPhotoIds)
    {
        var content = TestData.SettingsContent();
        return new UpdateSiteSettingsCommand(
            content.PhotographerNameHe,
            content.PhotographerNameEn,
            content.TaglineHe,
            content.TaglineEn,
            content.AboutHe,
            content.AboutEn,
            content.Phone,
            content.WhatsAppNumber,
            content.Email,
            content.Instagram,
            content.ServiceAreaHe,
            content.ServiceAreaEn,
            heroPhotoIds,
            null,
            Language.He);
    }

    private Photo Published()
    {
        var photo = TestData.Photo(_category, isPublished: true);
        _photos.Items.Add(photo);
        return photo;
    }

    private Task<Result<SiteSettingsDto>> Handle(UpdateSiteSettingsCommand command) =>
        new UpdateSiteSettingsHandler(_settings, _photos, _unitOfWork).Handle(command, CancellationToken.None);
}
