using RacheliOstPhoto.Api.Endpoints.Admin;

namespace RacheliOstPhoto.Api.Endpoints;

/// <summary>Mounts every endpoint group. Public API under <c>/api/v1</c>; media files outside it.</summary>
public static class ApiEndpoints
{
    public const string BasePath = "/api/v1";

    public static WebApplication MapApiEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var api = app.MapGroup(BasePath);

        api.MapSiteSettingsEndpoints();
        api.MapCategoryEndpoints();
        api.MapPhotoEndpoints();
        api.MapPackageEndpoints();
        api.MapTestimonialEndpoints();
        api.MapFaqEndpoints();
        api.MapBookingRequestEndpoints();
        api.MapClientLogEndpoints();

        api.MapAuthEndpoints();
        api.MapAdminEndpoints();

        app.MapMediaEndpoints();

        return app;
    }
}
