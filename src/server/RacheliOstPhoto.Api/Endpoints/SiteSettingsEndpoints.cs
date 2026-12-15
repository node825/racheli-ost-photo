using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.SiteSettings;
using RacheliOstPhoto.Application.SiteSettings.Queries;

namespace RacheliOstPhoto.Api.Endpoints;

public static class SiteSettingsEndpoints
{
    public static RouteGroupBuilder MapSiteSettingsEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/site-settings").WithTags("Site settings");

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetSiteSettingsQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetSiteSettings")
            .WithSummary("Site-wide texts, contact details and hero photos. Language from ?lang or Accept-Language.")
            .Produces<SiteSettingsDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}
