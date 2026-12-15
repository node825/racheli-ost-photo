using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Domain.Tests.SiteSettings;

/// <summary>The hero photo rule: none, or two to four distinct published photos.</summary>
public class SiteSettingsTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid D = Guid.NewGuid();
    private static readonly Guid E = Guid.NewGuid();

    private static readonly HashSet<Guid> Published = [A, B, C, D, E];

    [Fact]
    public void Create_StoresTrimmedContent_AndStartsWithNoHeroPhotos()
    {
        var settings = Domain.SiteSettings.SiteSettings.Create(Content());

        Assert.Equal("Racheli Ostrov", settings.PhotographerNameEn);
        Assert.Equal("0501234567", settings.Phone);
        Assert.Equal("972501234567", settings.WhatsAppNumber);
        Assert.Equal(string.Empty, settings.Email);
        Assert.Empty(settings.HeroPhotoIds);
    }

    [Fact]
    public void Update_EmptyPhotographerNameOrPhone_IsABugAndThrows()
    {
        var settings = NewSettings();

        Assert.Throws<DomainException>(() => settings.Update(Content() with { PhotographerNameHe = " " }));
        Assert.Throws<DomainException>(() => settings.Update(Content() with { Phone = "" }));
        Assert.Throws<DomainException>(() => settings.Update(Content() with { WhatsAppNumber = "" }));
    }

    [Fact]
    public void SetHeroPhotos_NoIds_SucceedsAndClearsTheHero()
    {
        var settings = NewSettings();
        settings.SetHeroPhotos([A, B], Published);

        var result = settings.SetHeroPhotos([], Published);

        Assert.True(result.IsSuccess);
        Assert.Empty(settings.HeroPhotoIds);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void SetHeroPhotos_TwoToFourPublishedIds_SucceedsInTheGivenOrder(int count)
    {
        var settings = NewSettings();
        var ids = new[] { D, A, C, B }.Take(count).ToList();

        var result = settings.SetHeroPhotos(ids, Published);

        Assert.True(result.IsSuccess);
        Assert.Equal(ids, settings.HeroPhotoIds);
    }

    [Fact]
    public void SetHeroPhotos_OneId_FailsWithCountInvalid()
    {
        var settings = NewSettings();

        var result = settings.SetHeroPhotos([A], Published);

        Assert.True(result.IsFailure);
        Assert.Equal(SiteSettingsErrors.HeroCountInvalid, result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void SetHeroPhotos_FiveIds_FailsWithCountInvalid()
    {
        var settings = NewSettings();

        var result = settings.SetHeroPhotos([A, B, C, D, E], Published);

        Assert.True(result.IsFailure);
        Assert.Equal(SiteSettingsErrors.HeroCountInvalid, result.Error);
    }

    [Fact]
    public void SetHeroPhotos_Duplicates_AreCollapsedBeforeCounting()
    {
        var settings = NewSettings();

        var ok = settings.SetHeroPhotos([A, A, B], Published);
        Assert.True(ok.IsSuccess);
        Assert.Equal([A, B], settings.HeroPhotoIds);

        var sameIdTwice = settings.SetHeroPhotos([A, A], Published);
        Assert.True(sameIdTwice.IsFailure);
        Assert.Equal(SiteSettingsErrors.HeroCountInvalid, sameIdTwice.Error);
    }

    [Fact]
    public void SetHeroPhotos_UnpublishedId_FailsAndKeepsThePreviousHero()
    {
        var settings = NewSettings();
        settings.SetHeroPhotos([A, B], Published);
        var unpublished = Guid.NewGuid();

        var result = settings.SetHeroPhotos([A, unpublished], Published);

        Assert.True(result.IsFailure);
        Assert.Equal(SiteSettingsErrors.HeroPhotoUnpublished, result.Error);
        Assert.Equal([A, B], settings.HeroPhotoIds);
    }

    [Fact]
    public void SetHeroPhotos_NullArguments_Throw()
    {
        var settings = NewSettings();

        Assert.Throws<ArgumentNullException>(() => settings.SetHeroPhotos(null!, Published));
        Assert.Throws<ArgumentNullException>(() => settings.SetHeroPhotos([A, B], null!));
    }

    [Fact]
    public void RemovePhoto_DropsTheIdAndKeepsTheOrderOfTheRest()
    {
        var settings = NewSettings();
        settings.SetHeroPhotos([A, B, C], Published);

        settings.RemovePhoto(B);

        Assert.Equal([A, C], settings.HeroPhotoIds);
    }

    [Fact]
    public void RemovePhoto_UnknownId_ChangesNothing()
    {
        var settings = NewSettings();
        settings.SetHeroPhotos([A, B], Published);

        settings.RemovePhoto(Guid.NewGuid());

        Assert.Equal([A, B], settings.HeroPhotoIds);
    }

    [Fact]
    public void RemovePhoto_MayLeaveFewerThanTheMinimum_SoTheHeroDegradesInsteadOfBreaking()
    {
        var settings = NewSettings();
        settings.SetHeroPhotos([A, B], Published);

        settings.RemovePhoto(A);

        Assert.Equal([B], settings.HeroPhotoIds);
    }

    [Fact]
    public void SetBackgroundPhoto_PublishedId_IsStoredAndNullClearsIt()
    {
        var settings = NewSettings();

        Assert.True(settings.SetBackgroundPhoto(A, Published).IsSuccess);
        Assert.Equal(A, settings.BackgroundPhotoId);

        Assert.True(settings.SetBackgroundPhoto(null, Published).IsSuccess);
        Assert.Null(settings.BackgroundPhotoId);
    }

    [Fact]
    public void SetBackgroundPhoto_UnpublishedId_FailsAndKeepsTheCurrentOne()
    {
        var settings = NewSettings();
        settings.SetBackgroundPhoto(A, Published);

        var result = settings.SetBackgroundPhoto(Guid.NewGuid(), Published);

        Assert.Equal(SiteSettingsErrors.BackgroundPhotoUnpublished, result.Error);
        Assert.Equal(A, settings.BackgroundPhotoId);
    }

    [Fact]
    public void RemovePhoto_ClearsTheBackgroundWhenItIsThatPhoto()
    {
        var settings = NewSettings();
        settings.SetBackgroundPhoto(A, Published);

        settings.RemovePhoto(A);

        Assert.Null(settings.BackgroundPhotoId);
    }

    private static Domain.SiteSettings.SiteSettings NewSettings() =>
        Domain.SiteSettings.SiteSettings.Create(Content());

    private static SiteSettingsContent Content() => new(
        PhotographerNameHe: "name he",
        PhotographerNameEn: "  Racheli Ostrov ",
        TaglineHe: "",
        TaglineEn: "",
        AboutHe: "",
        AboutEn: "",
        Phone: " 0501234567 ",
        WhatsAppNumber: "972501234567",
        Email: "   ",
        Instagram: "",
        ServiceAreaHe: "",
        ServiceAreaEn: "");
}
