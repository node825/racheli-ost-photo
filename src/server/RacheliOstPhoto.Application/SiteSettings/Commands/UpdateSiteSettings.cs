using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Validation;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Application.SiteSettings.Commands;

/// <summary>The "Site settings" tab: texts in both languages, contact details, the hero photos and the background photo.</summary>
public sealed record UpdateSiteSettingsCommand(
    string PhotographerNameHe,
    string PhotographerNameEn,
    string TaglineHe,
    string TaglineEn,
    string AboutHe,
    string AboutEn,
    string Phone,
    string WhatsAppNumber,
    string Email,
    string Instagram,
    string ServiceAreaHe,
    string ServiceAreaEn,
    IReadOnlyList<Guid> HeroPhotoIds,
    Guid? BackgroundPhotoId,
    Language Language) : IRequest<Result<SiteSettingsDto>>;

internal sealed class UpdateSiteSettingsValidator : AbstractValidator<UpdateSiteSettingsCommand>
{
    public UpdateSiteSettingsValidator()
    {
        RuleFor(c => c.PhotographerNameHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(Domain.SiteSettings.SiteSettings.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.PhotographerNameEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(Domain.SiteSettings.SiteSettings.NameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.TaglineHe).MaximumLength(Domain.SiteSettings.SiteSettings.TaglineMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.TaglineEn).MaximumLength(Domain.SiteSettings.SiteSettings.TaglineMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.AboutHe).MaximumLength(Domain.SiteSettings.SiteSettings.AboutMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.AboutEn).MaximumLength(Domain.SiteSettings.SiteSettings.AboutMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.Phone).NotEmpty().WithErrorCode("validation.required").Matches(Patterns.IsraeliPhoneRegex()).WithErrorCode("settings.phone.invalid");
        RuleFor(c => c.WhatsAppNumber).NotEmpty().WithErrorCode("validation.required").Matches(Patterns.InternationalDigitsRegex()).WithErrorCode("settings.whatsapp.invalid");
        RuleFor(c => c.Email).EmailAddress().WithErrorCode("validation.email").MaximumLength(Domain.SiteSettings.SiteSettings.EmailMaxLength).WithErrorCode("validation.too_long").When(c => !string.IsNullOrWhiteSpace(c.Email));
        RuleFor(c => c.Instagram).MaximumLength(Domain.SiteSettings.SiteSettings.InstagramMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.ServiceAreaHe).MaximumLength(Domain.SiteSettings.SiteSettings.ServiceAreaMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.ServiceAreaEn).MaximumLength(Domain.SiteSettings.SiteSettings.ServiceAreaMaxLength).WithErrorCode("validation.too_long");
        RuleFor(c => c.HeroPhotoIds).NotNull().WithErrorCode("validation.required");
    }
}

internal sealed class UpdateSiteSettingsHandler(ISiteSettingsRepository siteSettings, IPhotoRepository photos, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSiteSettingsCommand, Result<SiteSettingsDto>>
{
    public async Task<Result<SiteSettingsDto>> Handle(UpdateSiteSettingsCommand request, CancellationToken cancellationToken)
    {
        var settings = await siteSettings.GetAsync(cancellationToken);
        if (settings is null)
        {
            return Result.Failure<SiteSettingsDto>(SiteSettingsErrors.NotFound);
        }

        settings.Update(new SiteSettingsContent(
            request.PhotographerNameHe,
            request.PhotographerNameEn,
            request.TaglineHe,
            request.TaglineEn,
            request.AboutHe,
            request.AboutEn,
            request.Phone,
            request.WhatsAppNumber,
            request.Email,
            request.Instagram,
            request.ServiceAreaHe,
            request.ServiceAreaEn));

        IReadOnlyList<Guid> chosenIds = request.BackgroundPhotoId is { } backgroundId
            ? [.. request.HeroPhotoIds, backgroundId]
            : request.HeroPhotoIds;
        var publishedIds = await photos.GetPublishedIdsAsync(chosenIds, cancellationToken);

        var hero = settings.SetHeroPhotos(request.HeroPhotoIds, publishedIds);
        if (hero.IsFailure)
        {
            return Result.Failure<SiteSettingsDto>(hero.Error);
        }

        var background = settings.SetBackgroundPhoto(request.BackgroundPhotoId, publishedIds);
        if (background.IsFailure)
        {
            return Result.Failure<SiteSettingsDto>(background.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        IReadOnlyList<Guid> savedIds = settings.BackgroundPhotoId is { } savedBackgroundId
            ? [.. settings.HeroPhotoIds, savedBackgroundId]
            : settings.HeroPhotoIds;
        var savedPhotos = await photos.GetByIdsAsync(savedIds, cancellationToken);
        var photoById = savedPhotos.ToDictionary(photo => photo.Id);
        IReadOnlyList<PhotoDto> heroDtos = settings.HeroPhotoIds
            .Where(photoById.ContainsKey)
            .Select(id => photoById[id].ToDto(request.Language))
            .ToList();
        var backgroundDto = settings.BackgroundPhotoId is { } chosenBackgroundId && photoById.TryGetValue(chosenBackgroundId, out var backgroundPhoto)
            ? backgroundPhoto.ToDto(request.Language)
            : null;

        return Result.Success(settings.ToDto(request.Language, heroDtos, backgroundDto));
    }
}
