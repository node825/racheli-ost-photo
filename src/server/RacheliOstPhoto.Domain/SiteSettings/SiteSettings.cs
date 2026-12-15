using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.SiteSettings;

/// <summary>
/// The single row of site-wide content and contact details that the admin edits in "Content and settings".
/// Hero photos and the page background photo are chosen from published photos only; an empty list means the
/// hero is not configured yet, and no background photo means the plain ground colour.
/// </summary>
public sealed class SiteSettings : Entity
{
    public const int MinHeroPhotos = 2;
    public const int MaxHeroPhotos = 4;
    public const int NameMaxLength = 80;
    public const int TaglineMaxLength = 200;
    public const int AboutMaxLength = 4000;
    public const int PhoneMaxLength = 20;
    public const int EmailMaxLength = 200;
    public const int InstagramMaxLength = 100;
    public const int ServiceAreaMaxLength = 200;

    private List<Guid> _heroPhotoIds = [];

    private SiteSettings()
    {
        // EF Core materialisation.
    }

    public string PhotographerNameHe { get; private set; } = string.Empty;

    public string PhotographerNameEn { get; private set; } = string.Empty;

    public string TaglineHe { get; private set; } = string.Empty;

    public string TaglineEn { get; private set; } = string.Empty;

    public string AboutHe { get; private set; } = string.Empty;

    public string AboutEn { get; private set; } = string.Empty;

    public string Phone { get; private set; } = string.Empty;

    /// <summary>International digits only, for <c>wa.me</c> links: <c>972534199158</c>.</summary>
    public string WhatsAppNumber { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Instagram { get; private set; } = string.Empty;

    public string ServiceAreaHe { get; private set; } = string.Empty;

    public string ServiceAreaEn { get; private set; } = string.Empty;

    /// <summary>Ids of the published photos shown in the home page hero, in display order.</summary>
    public IReadOnlyList<Guid> HeroPhotoIds => _heroPhotoIds.AsReadOnly();

    /// <summary>The published photo shown, heavily faded, behind the content of the public pages.</summary>
    public Guid? BackgroundPhotoId { get; private set; }

    public static SiteSettings Create(SiteSettingsContent content)
    {
        var settings = new SiteSettings();
        settings.Update(content);
        return settings;
    }

    public void Update(SiteSettingsContent content)
    {
        PhotographerNameHe = Ensure.NotEmpty(content.PhotographerNameHe, nameof(content.PhotographerNameHe), NameMaxLength);
        PhotographerNameEn = Ensure.NotEmpty(content.PhotographerNameEn, nameof(content.PhotographerNameEn), NameMaxLength);
        TaglineHe = Ensure.Text(content.TaglineHe, nameof(content.TaglineHe), TaglineMaxLength);
        TaglineEn = Ensure.Text(content.TaglineEn, nameof(content.TaglineEn), TaglineMaxLength);
        AboutHe = Ensure.Text(content.AboutHe, nameof(content.AboutHe), AboutMaxLength);
        AboutEn = Ensure.Text(content.AboutEn, nameof(content.AboutEn), AboutMaxLength);
        Phone = Ensure.NotEmpty(content.Phone, nameof(content.Phone), PhoneMaxLength);
        WhatsAppNumber = Ensure.NotEmpty(content.WhatsAppNumber, nameof(content.WhatsAppNumber), PhoneMaxLength);
        Email = Ensure.Text(content.Email, nameof(content.Email), EmailMaxLength);
        Instagram = Ensure.Text(content.Instagram, nameof(content.Instagram), InstagramMaxLength);
        ServiceAreaHe = Ensure.Text(content.ServiceAreaHe, nameof(content.ServiceAreaHe), ServiceAreaMaxLength);
        ServiceAreaEn = Ensure.Text(content.ServiceAreaEn, nameof(content.ServiceAreaEn), ServiceAreaMaxLength);
    }

    /// <summary>
    /// Sets the hero photos: either none, or two to four distinct ids that all belong to published photos.
    /// The caller supplies the set of published ids because the entity does not load photos.
    /// </summary>
    public Result SetHeroPhotos(IReadOnlyCollection<Guid> photoIds, IReadOnlySet<Guid> publishedPhotoIds)
    {
        ArgumentNullException.ThrowIfNull(photoIds);
        ArgumentNullException.ThrowIfNull(publishedPhotoIds);

        var distinct = photoIds.Distinct().ToList();

        if (distinct.Count == 0)
        {
            _heroPhotoIds = [];
            return Result.Success();
        }

        if (distinct.Count is < MinHeroPhotos or > MaxHeroPhotos)
        {
            return Result.Failure(SiteSettingsErrors.HeroCountInvalid);
        }

        if (distinct.Any(id => !publishedPhotoIds.Contains(id)))
        {
            return Result.Failure(SiteSettingsErrors.HeroPhotoUnpublished);
        }

        _heroPhotoIds = distinct;
        return Result.Success();
    }

    /// <summary>Sets or clears the page background photo; it must be a published photo.</summary>
    public Result SetBackgroundPhoto(Guid? photoId, IReadOnlySet<Guid> publishedPhotoIds)
    {
        ArgumentNullException.ThrowIfNull(publishedPhotoIds);

        if (photoId is { } id && !publishedPhotoIds.Contains(id))
        {
            return Result.Failure(SiteSettingsErrors.BackgroundPhotoUnpublished);
        }

        BackgroundPhotoId = photoId;
        return Result.Success();
    }

    /// <summary>Drops a photo from the hero and the background when it is unpublished or deleted.</summary>
    public void RemovePhoto(Guid photoId)
    {
        _heroPhotoIds.Remove(photoId);

        if (BackgroundPhotoId == photoId)
        {
            BackgroundPhotoId = null;
        }
    }
}

/// <summary>All editable text and contact fields of <see cref="SiteSettings"/>, grouped so updates stay one call.</summary>
public sealed record SiteSettingsContent(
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
    string ServiceAreaEn);
