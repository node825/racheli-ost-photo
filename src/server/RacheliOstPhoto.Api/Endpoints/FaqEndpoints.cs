using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Faq;
using RacheliOstPhoto.Application.Faq.Queries;

namespace RacheliOstPhoto.Api.Endpoints;

public static class FaqEndpoints
{
    public static RouteGroupBuilder MapFaqEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/faq").WithTags("FAQ");

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetActiveFaqQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetFaq")
            .WithSummary("Active FAQ items grouped by section: before, during, after.")
            .Produces<IReadOnlyList<FaqSectionDto>>();

        return api;
    }
}
