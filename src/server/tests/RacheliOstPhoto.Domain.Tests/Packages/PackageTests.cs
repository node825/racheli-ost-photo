using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Domain.Tests.Packages;

/// <summary>Price, duration and included-photo rules, the feature list and the highlighted flag.</summary>
public class PackageTests
{
    [Fact]
    public void Create_ValidInput_StartsActiveNotHighlightedNotSample()
    {
        var result = Package.Create("outdoor", " name he ", " name en ", " desc he ", "", 450m, 60, 10, 1);

        Assert.True(result.IsSuccess);
        var package = result.Value;
        Assert.Equal("outdoor", package.Slug);
        Assert.Equal("name he", package.NameHe);
        Assert.Equal("desc he", package.DescriptionHe);
        Assert.Equal(string.Empty, package.DescriptionEn);
        Assert.Equal(450m, package.PriceIls);
        Assert.Equal(60, package.DurationMinutes);
        Assert.Equal(10, package.IncludedPhotos);
        Assert.True(package.IsActive);
        Assert.False(package.IsHighlighted);
        Assert.False(package.IsSample);
        Assert.Empty(package.Features);
    }

    [Fact]
    public void Create_HighlightedAndSampleFlags_AreStored()
    {
        var package = Package.Create("studio", "he", "en", "", "", 300m, 45, 5, 0, isHighlighted: true, isSample: true).Value;

        Assert.True(package.IsHighlighted);
        Assert.True(package.IsSample);
    }

    [Fact]
    public void Create_InvalidSlug_Fails()
    {
        var result = Package.Create("Outdoor Session", "he", "en", "", "", 450m, 60, 10, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(PackageErrors.InvalidSlug, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_NonPositivePrice_Fails(decimal priceIls)
    {
        var result = Package.Create("outdoor", "he", "en", "", "", priceIls, 60, 10, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(PackageErrors.PriceNotPositive, result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void Create_SmallestPositivePrice_Succeeds()
    {
        Assert.True(Package.Create("outdoor", "he", "en", "", "", 0.01m, 60, 10, 0).IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_FewerThanOneIncludedPhoto_Fails(int includedPhotos)
    {
        var result = Package.Create("outdoor", "he", "en", "", "", 450m, 60, includedPhotos, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(PackageErrors.IncludedPhotosTooFew, result.Error);
    }

    [Theory]
    [InlineData(14)]
    [InlineData(0)]
    [InlineData(-60)]
    public void Create_DurationShorterThanFifteenMinutes_Fails(int durationMinutes)
    {
        var result = Package.Create("outdoor", "he", "en", "", "", 450m, durationMinutes, 10, 0);

        Assert.True(result.IsFailure);
        Assert.Equal(PackageErrors.DurationTooShort, result.Error);
    }

    [Fact]
    public void Create_ExactlyFifteenMinutesAndOnePhoto_Succeeds()
    {
        Assert.Equal(15, Package.MinDurationMinutes);
        Assert.True(Package.Create("mini", "he", "en", "", "", 100m, Package.MinDurationMinutes, 1, 0).IsSuccess);
    }

    [Fact]
    public void Create_EmptyNameOrNegativeSortOrder_IsABugAndThrows()
    {
        Assert.Throws<DomainException>(() => Package.Create("outdoor", "", "en", "", "", 450m, 60, 10, 0));
        Assert.Throws<DomainException>(() => Package.Create("outdoor", "he", "en", "", "", 450m, 60, 10, -1));
    }

    [Fact]
    public void Slug_HasNoPublicSetter()
    {
        var setter = typeof(Package).GetProperty(nameof(Package.Slug))!.SetMethod;

        Assert.NotNull(setter);
        Assert.False(setter.IsPublic);
    }

    [Fact]
    public void Update_ValidInput_ChangesEverythingButTheSlug()
    {
        var package = NewPackage();

        var result = package.Update(" new he ", " new en ", "desc", "desc", 999m, 90, 20, isHighlighted: true);

        Assert.True(result.IsSuccess);
        Assert.Equal("outdoor", package.Slug);
        Assert.Equal("new he", package.NameHe);
        Assert.Equal(999m, package.PriceIls);
        Assert.Equal(90, package.DurationMinutes);
        Assert.Equal(20, package.IncludedPhotos);
        Assert.True(package.IsHighlighted);
    }

    [Fact]
    public void Update_BrokenNumericRule_FailsAndChangesNothing()
    {
        var package = NewPackage();

        var result = package.Update("new he", "new en", "", "", 0m, 90, 20, isHighlighted: true);

        Assert.True(result.IsFailure);
        Assert.Equal(PackageErrors.PriceNotPositive, result.Error);
        Assert.Equal("name he", package.NameHe);
        Assert.Equal(450m, package.PriceIls);
        Assert.Equal(60, package.DurationMinutes);
        Assert.False(package.IsHighlighted);
    }

    [Fact]
    public void Update_CanClearTheHighlightedFlag()
    {
        var package = Package.Create("studio", "he", "en", "", "", 300m, 45, 5, 0, isHighlighted: true).Value;

        package.Update("he", "en", "", "", 300m, 45, 5, isHighlighted: false);

        Assert.False(package.IsHighlighted);
    }

    [Fact]
    public void ReplaceFeatures_NumbersFeaturesInTheGivenOrder_AndLinksThemToThePackage()
    {
        var package = NewPackage();

        package.ReplaceFeatures(
        [
            new PackageFeatureText("first he", "first en"),
            new PackageFeatureText("second he", "second en"),
            new PackageFeatureText("third he", "third en"),
        ]);

        Assert.Equal(3, package.Features.Count);
        Assert.Equal([0, 1, 2], package.Features.Select(feature => feature.SortOrder));
        Assert.Equal(["first en", "second en", "third en"], package.Features.Select(feature => feature.TextEn));
        Assert.All(package.Features, feature => Assert.Equal(package.Id, feature.PackageId));
    }

    [Fact]
    public void ReplaceFeatures_ReplacesThePreviousList_AndEmptyInputClearsIt()
    {
        var package = NewPackage();
        package.ReplaceFeatures([new PackageFeatureText("old he", "old en")]);

        package.ReplaceFeatures([new PackageFeatureText("new he", "new en")]);
        var only = Assert.Single(package.Features);
        Assert.Equal("new en", only.TextEn);

        package.ReplaceFeatures([]);
        Assert.Empty(package.Features);
    }

    [Fact]
    public void ReplaceFeatures_TrimsTexts_AndRejectsEmptyOnes()
    {
        var package = NewPackage();

        package.ReplaceFeatures([new PackageFeatureText("  he  ", "  en  ")]);
        Assert.Equal("he", package.Features[0].TextHe);
        Assert.Equal("en", package.Features[0].TextEn);

        Assert.Throws<DomainException>(() => package.ReplaceFeatures([new PackageFeatureText("he", "   ")]));
        Assert.Throws<DomainException>(() =>
            package.ReplaceFeatures([new PackageFeatureText(new string('x', PackageFeature.TextMaxLength + 1), "en")]));
        Assert.Throws<ArgumentNullException>(() => package.ReplaceFeatures(null!));
    }

    [Fact]
    public void SetActive_And_SetSortOrder_FollowTheUsualRules()
    {
        var package = NewPackage();

        package.SetActive(false);
        package.SetSortOrder(4);

        Assert.False(package.IsActive);
        Assert.Equal(4, package.SortOrder);
        Assert.Throws<DomainException>(() => package.SetSortOrder(-1));
    }

    private static Package NewPackage() =>
        Package.Create("outdoor", "name he", "name en", "", "", 450m, 60, 10, 0).Value;
}
