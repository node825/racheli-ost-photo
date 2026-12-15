using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.SiteSettings;
using RacheliOstPhoto.Application.SiteSettings.Commands;
using RacheliOstPhoto.Application.SiteSettings.Queries;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>
/// The "Site settings" tab. The DTO already carries both languages and the hero photo ids, so the admin GET
/// returns the same shape as the public one.
/// </summary>
public static class AdminSiteSettingsEndpoints
{
    public static RouteGroupBuilder MapAdminSiteSettingsEndpoints(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/site-settings")
            .WithTags("Admin: Site settings")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetSiteSettingsQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetSiteSettings")
            .WithSummary("Full site settings: texts in both languages, contact details and hero photo ids.")
            .Produces<SiteSettingsDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", async (UpdateSiteSettingsRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(request.ToCommand(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdateSiteSettings")
            .WithSummary("Replaces every setting. Hero photos: none, or two to four published photo ids; background photo: none or one published photo id.")
            .Accepts<UpdateSiteSettingsRequest>("application/json")
            .Produces<SiteSettingsDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>The settings body: the whole row, since the editor always saves the complete form.</summary>
public sealed record UpdateSiteSettingsRequest(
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
    Guid? BackgroundPhotoId = null)
{
    public UpdateSiteSettingsCommand ToCommand(Language language) =>
        new(
            PhotographerNameHe,
            PhotographerNameEn,
            TaglineHe,
            TaglineEn,
            AboutHe,
            AboutEn,
            Phone,
            WhatsAppNumber,
            Email,
            Instagram,
            ServiceAreaHe,
            ServiceAreaEn,
            HeroPhotoIds,
            BackgroundPhotoId,
            language);
}
