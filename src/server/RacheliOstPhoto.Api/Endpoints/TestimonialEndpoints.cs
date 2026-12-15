using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Testimonials;
using RacheliOstPhoto.Application.Testimonials.Queries;

namespace RacheliOstPhoto.Api.Endpoints;

public static class TestimonialEndpoints
{
    public static RouteGroupBuilder MapTestimonialEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/testimonials").WithTags("Testimonials");

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublishedTestimonialsQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetTestimonials")
            .WithSummary("Published parent testimonials, in display order.")
            .Produces<IReadOnlyList<TestimonialDto>>();

        return api;
    }
}
