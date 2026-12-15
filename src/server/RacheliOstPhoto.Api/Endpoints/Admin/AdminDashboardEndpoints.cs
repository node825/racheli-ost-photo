using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Dashboard;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary><c>GET /admin/dashboard</c>: the counts and the latest requests shown on the admin home screen.</summary>
public static class AdminDashboardEndpoints
{
    public static RouteGroupBuilder MapAdminDashboardEndpoints(this RouteGroupBuilder admin)
    {
        // The parent group requires the admin policy; documenting the 401 once here covers every endpoint of the group.
        var group = admin.MapGroup("/dashboard").WithTags("Admin: Dashboard").ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetDashboardSummaryQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetDashboard")
            .WithSummary("New requests, requests this month, published, unpublished and total photos, plus the five latest requests.")
            .Produces<DashboardSummaryDto>();

        return admin;
    }
}
