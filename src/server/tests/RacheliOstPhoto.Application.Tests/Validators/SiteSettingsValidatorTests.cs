using RacheliOstPhoto.Application.SiteSettings.Commands;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.Common;
using SiteSettingsEntity = RacheliOstPhoto.Domain.SiteSettings.SiteSettings;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>
/// Site settings: names required, texts within limits, an Israeli phone, a digits-only WhatsApp number and an
/// optional email. The hero count and "published only" rules belong to the entity and are tested with the handler.
/// </summary>
public sealed class SiteSettingsValidatorTests
{
    private readonly UpdateSiteSettingsValidator _validator = new();

    [Fact]
    public void ValidCommand_Passes() =>
        ValidatorAssert.Passes(_validator, Command());

    [Theory]
    [InlineData("PhotographerNameHe")]
    [InlineData("PhotographerNameEn")]
    public void EmptyPhotographerName_IsRequired(string property)
    {
        var command = property == "PhotographerNameHe"
            ? Command() with { PhotographerNameHe = string.Empty }
            : Command() with { PhotographerNameEn = string.Empty };

        ValidatorAssert.Fails(_validator, command, property, "validation.required");
    }

    [Fact]
    public void PhotographerNameAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command() with { PhotographerNameEn = new string('n', SiteSettingsEntity.NameMaxLength) });

    [Fact]
    public void PhotographerNameOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { PhotographerNameHe = new string('n', SiteSettingsEntity.NameMaxLength + 1) }, "PhotographerNameHe", "validation.too_long");

    [Fact]
    public void EmptyOptionalTexts_Pass() =>
        ValidatorAssert.Passes(_validator, Command() with
        {
            TaglineHe = string.Empty,
            TaglineEn = string.Empty,
            AboutHe = string.Empty,
            AboutEn = string.Empty,
            Instagram = string.Empty,
            ServiceAreaHe = string.Empty,
            ServiceAreaEn = string.Empty,
            Email = string.Empty,
        });

    [Fact]
    public void TaglineOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { TaglineEn = new string('t', SiteSettingsEntity.TaglineMaxLength + 1) }, "TaglineEn", "validation.too_long");

    [Fact]
    public void AboutAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command() with { AboutHe = new string('a', SiteSettingsEntity.AboutMaxLength) });

    [Fact]
    public void AboutOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { AboutHe = new string('a', SiteSettingsEntity.AboutMaxLength + 1) }, "AboutHe", "validation.too_long");

    [Fact]
    public void InstagramOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { Instagram = new string('i', SiteSettingsEntity.InstagramMaxLength + 1) }, "Instagram", "validation.too_long");

    [Fact]
    public void ServiceAreaOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { ServiceAreaEn = new string('s', SiteSettingsEntity.ServiceAreaMaxLength + 1) }, "ServiceAreaEn", "validation.too_long");

    [Fact]
    public void EmptyPhone_IsRequired() =>
        ValidatorAssert.Fails(_validator, Command() with { Phone = string.Empty }, "Phone", "validation.required");

    [Theory]
    [InlineData("+972534199158")]
    [InlineData("053419915")]
    public void NonIsraeliPhone_IsInvalid(string phone) =>
        ValidatorAssert.Fails(_validator, Command() with { Phone = phone }, "Phone", "settings.phone.invalid");

    [Fact]
    public void EmptyWhatsAppNumber_IsRequired() =>
        ValidatorAssert.Fails(_validator, Command() with { WhatsAppNumber = string.Empty }, "WhatsAppNumber", "validation.required");

    [Theory]
    [InlineData("+972534199158")]
    [InlineData("053419915")]
    [InlineData("972-534199158")]
    public void WhatsAppNumberNotInternationalDigits_IsInvalid(string number) =>
        ValidatorAssert.Fails(_validator, Command() with { WhatsAppNumber = number }, "WhatsAppNumber", "settings.whatsapp.invalid");

    [Fact]
    public void EmailWithoutAnAtSign_IsInvalid() =>
        ValidatorAssert.Fails(_validator, Command() with { Email = "racheli.example.com" }, "Email", "validation.email");

    [Fact]
    public void EmailOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command() with { Email = "a@" + new string('b', SiteSettingsEntity.EmailMaxLength - 1) }, "Email", "validation.too_long");

    [Fact]
    public void NullHeroPhotoIds_IsRequired() =>
        ValidatorAssert.Fails(_validator, Command() with { HeroPhotoIds = null! }, "HeroPhotoIds", "validation.required");

    [Fact]
    public void EmptyHeroPhotoIds_Passes() =>
        ValidatorAssert.Passes(_validator, Command() with { HeroPhotoIds = [] });

    private static UpdateSiteSettingsCommand Command()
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
            [Guid.CreateVersion7(), Guid.CreateVersion7()],
            null,
            Language.He);
    }
}
