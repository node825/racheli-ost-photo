using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Packages.Commands;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>
/// Package rules shared by create and update: price, duration, included photos and the feature list.
/// The shared rules override property names to camelCase, so the expected names here are lower-case.
/// </summary>
public sealed class PackageValidatorsTests
{
    private readonly CreatePackageValidator _create = new();
    private readonly UpdatePackageValidator _update = new();

    [Fact]
    public void Create_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_create, Create());

    [Theory]
    [InlineData("")]
    [InlineData("Outdoor Session")]
    [InlineData("outdoor_session")]
    public void Create_MalformedSlug_IsInvalid(string slug) =>
        ValidatorAssert.Fails(_create, Create(slug: slug), "Slug", "package.slug.invalid");

    [Fact]
    public void Create_EmptyNames_AreRequired()
    {
        var command = Create(nameHe: string.Empty, nameEn: string.Empty);

        ValidatorAssert.Fails(_create, command, "nameHe", "validation.required");
        ValidatorAssert.Fails(_create, command, "nameEn", "validation.required");
    }

    [Fact]
    public void Create_MissingFeatureList_IsRequired() =>
        ValidatorAssert.Fails(_create, Create() with { Features = null! }, "features", "validation.required");

    [Fact]
    public void Update_MissingFeatureList_IsRequired()
    {
        var command = Update() with { Features = null! };

        ValidatorAssert.Fails(_update, command, "features", "validation.required");
    }

    [Fact]
    public void Create_NameOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(nameHe: new string('n', Package.NameMaxLength + 1)), "nameHe", "validation.too_long");

    [Fact]
    public void Create_DescriptionOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(descriptionEn: new string('d', Package.DescriptionMaxLength + 1)), "descriptionEn", "validation.too_long");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_PriceNotAboveZero_IsNotPositive(decimal price) =>
        ValidatorAssert.Fails(_create, Create(price: price), "priceIls", "package.price.not_positive");

    [Fact]
    public void Create_SmallestPositivePrice_Passes() =>
        ValidatorAssert.Passes(_create, Create(price: 0.01m));

    [Fact]
    public void Create_DurationAtTheMinimum_Passes() =>
        ValidatorAssert.Passes(_create, Create(duration: Package.MinDurationMinutes));

    [Fact]
    public void Create_DurationOneBelowTheMinimum_IsTooShort() =>
        ValidatorAssert.Fails(_create, Create(duration: Package.MinDurationMinutes - 1), "durationMinutes", "package.duration.too_short");

    [Fact]
    public void Create_OneIncludedPhoto_Passes() =>
        ValidatorAssert.Passes(_create, Create(includedPhotos: 1));

    [Fact]
    public void Create_ZeroIncludedPhotos_IsTooFew() =>
        ValidatorAssert.Fails(_create, Create(includedPhotos: 0), "includedPhotos", "package.included_photos.too_few");

    [Fact]
    public void Create_NoFeatures_IsAllowed() =>
        ValidatorAssert.Passes(_create, Create(features: []));

    [Fact]
    public void Create_TwelveFeatures_Pass() =>
        ValidatorAssert.Passes(_create, Create(features: Features(PackageFeatureInputsValidator.MaxFeatures)));

    [Fact]
    public void Create_ThirteenFeatures_AreTooMany() =>
        ValidatorAssert.Fails(_create, Create(features: Features(PackageFeatureInputsValidator.MaxFeatures + 1)), "features", "validation.too_many");

    [Fact]
    public void Create_FeatureWithEmptyText_NamesTheRow() =>
        ValidatorAssert.Fails(_create, Create(features: [new PackageFeatureInput("ok", "ok"), new PackageFeatureInput(string.Empty, "ok")]), "features[1].TextHe", "validation.required");

    [Fact]
    public void Create_FeatureTextOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(features: [new PackageFeatureInput("ok", new string('t', PackageFeature.TextMaxLength + 1))]), "features[0].TextEn", "validation.too_long");

    [Fact]
    public void Update_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_update, Update());

    [Fact]
    public void Update_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(id: Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Update_SharesTheNumberRulesWithCreate()
    {
        var command = Update(price: 0, duration: 5, includedPhotos: 0);

        ValidatorAssert.Fails(_update, command, "priceIls", "package.price.not_positive");
        ValidatorAssert.Fails(_update, command, "durationMinutes", "package.duration.too_short");
        ValidatorAssert.Fails(_update, command, "includedPhotos", "package.included_photos.too_few");
    }

    [Fact]
    public void SetActive_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new SetPackageActiveValidator(), new SetPackageActiveCommand(Guid.Empty, true, Language.He), "Id", "validation.required");

    [Fact]
    public void Reorder_EmptyList_IsRequired() =>
        ValidatorAssert.Fails(new ReorderPackagesValidator(), new ReorderPackagesCommand([]), "Items", "validation.required");

    [Fact]
    public void Reorder_ValidRows_Pass() =>
        ValidatorAssert.Passes(new ReorderPackagesValidator(), new ReorderPackagesCommand([new SortOrderItem(Guid.CreateVersion7(), 0)]));

    private static PackageFeatureInput[] Features(int count) =>
        Enumerable.Range(0, count).Select(_ => new PackageFeatureInput("Feature He", "Feature En")).ToArray();

    private static CreatePackageCommand Create(
        string slug = "outdoor-session",
        string nameHe = "Name He",
        string nameEn = "Name En",
        string descriptionHe = "Desc He",
        string descriptionEn = "Desc En",
        decimal price = 950m,
        int duration = 60,
        int includedPhotos = 20,
        IReadOnlyList<PackageFeatureInput>? features = null) =>
        new(slug, nameHe, nameEn, descriptionHe, descriptionEn, price, duration, includedPhotos, IsHighlighted: false, features ?? Features(2), Language.He);

    private static UpdatePackageCommand Update(Guid? id = null, decimal price = 950m, int duration = 60, int includedPhotos = 20) =>
        new(id ?? Guid.CreateVersion7(), "Name He", "Name En", "Desc He", "Desc En", price, duration, includedPhotos, IsHighlighted: true, Features(1), Language.He);
}
