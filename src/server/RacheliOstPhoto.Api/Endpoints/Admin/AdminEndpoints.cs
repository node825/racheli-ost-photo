using RacheliOstPhoto.Api.Security;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>
/// Mounts the admin API under <c>/api/v1/admin</c>. The policy sits on the whole group, so no single admin endpoint
/// can forget it: a request without a valid admin token answers 401 ProblemDetails before any handler runs.
/// </summary>
public static class AdminEndpoints
{
    public const string BasePath = "/admin";

    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup(BasePath).RequireAuthorization(AuthPolicies.AdminOnly);

        // One group per aggregate, in the order of the admin navigation.
        admin.MapAdminDashboardEndpoints();
        admin.MapAdminPhotoEndpoints();
        admin.MapAdminCategoryEndpoints();
        admin.MapAdminPackageEndpoints();
        admin.MapAdminBookingRequestEndpoints();
        admin.MapAdminTestimonialEndpoints();
        admin.MapAdminFaqEndpoints();
        admin.MapAdminSiteSettingsEndpoints();

        return admin;
    }
}
