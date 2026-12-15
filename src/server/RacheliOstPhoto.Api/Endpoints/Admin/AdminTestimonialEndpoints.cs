using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Testimonials;
using RacheliOstPhoto.Application.Testimonials.Commands;
using RacheliOstPhoto.Application.Testimonials.Queries;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>Parent testimonials as the admin edits them: all of them, published or not.</summary>
public static class AdminTestimonialEndpoints
{
    public static RouteGroupBuilder MapAdminTestimonialEndpoints(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/testimonials")
            .WithTags("Admin: Testimonials")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetAllTestimonialsQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetTestimonials")
            .WithSummary("Every testimonial, published or not, in display order.")
            .Produces<IReadOnlyList<TestimonialDto>>();

        group.MapPost("/", async (CreateTestimonialRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(request.ToCommand(http.ResolveLanguage()), cancellationToken)).ToCreatedResult(http, created => $"{http.Request.Path}/{created.Id}"))
            .WithName("AdminCreateTestimonial")
            .WithSummary("Adds a testimonial at the end of the list.")
            .Accepts<CreateTestimonialRequest>("application/json")
            .Produces<TestimonialDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", async (Guid id, UpdateTestimonialRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(request.ToCommand(id, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdateTestimonial")
            .WithSummary("Replaces the texts, author, linked photo and position of a testimonial.")
            .Accepts<UpdateTestimonialRequest>("application/json")
            .Produces<TestimonialDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeleteTestimonialCommand(id), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminDeleteTestimonial")
            .WithSummary("Deletes a testimonial.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/published", async (Guid id, SetTestimonialPublishedRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new SetTestimonialPublishedCommand(id, request.IsPublished, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminSetTestimonialPublished")
            .WithSummary("Shows or hides a testimonial on the public site.")
            .Accepts<SetTestimonialPublishedRequest>("application/json")
            .Produces<TestimonialDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>The create body; the position is assigned by the server (end of the list).</summary>
public sealed record CreateTestimonialRequest(string AuthorName, string TextHe, string TextEn, Guid? PhotoId, bool IsPublished)
{
    public CreateTestimonialCommand ToCommand(Language language) =>
        new(AuthorName, TextHe, TextEn, PhotoId, IsPublished, language);
}

/// <summary>The update body; the route supplies the id and the published flag has its own PATCH.</summary>
public sealed record UpdateTestimonialRequest(string AuthorName, string TextHe, string TextEn, Guid? PhotoId, int SortOrder)
{
    public UpdateTestimonialCommand ToCommand(Guid id, Language language) =>
        new(id, AuthorName, TextHe, TextEn, PhotoId, SortOrder, language);
}

/// <summary>The published toggle body <c>{ isPublished }</c>.</summary>
public sealed record SetTestimonialPublishedRequest(bool IsPublished);
