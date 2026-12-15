using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Faq;
using RacheliOstPhoto.Application.Faq.Commands;
using RacheliOstPhoto.Application.Faq.Queries;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>The FAQ editor: a flat list of every item, active or not, with create, update, delete and reorder.</summary>
public static class AdminFaqEndpoints
{
    public static RouteGroupBuilder MapAdminFaqEndpoints(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/faq")
            .WithTags("Admin: FAQ")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetAllFaqQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetFaq")
            .WithSummary("Every FAQ item, active or not, flat and ordered by section then position.")
            .Produces<IReadOnlyList<FaqItemDto>>();

        group.MapPost("/", async (FaqItemRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(request.ToCreateCommand(http.ResolveLanguage()), cancellationToken)).ToCreatedResult(http, created => $"{http.Request.Path}/{created.Id}"))
            .WithName("AdminCreateFaqItem")
            .WithSummary("Adds a question at the end of its section.")
            .Accepts<FaqItemRequest>("application/json")
            .Produces<FaqItemDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        // The {id:guid} constraint keeps "/reorder" from being read as an id.
        group.MapPut("/{id:guid}", async (Guid id, FaqItemRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(request.ToUpdateCommand(id, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdateFaqItem")
            .WithSummary("Replaces the section, texts and active flag of a question.")
            .Accepts<FaqItemRequest>("application/json")
            .Produces<FaqItemDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeleteFaqItemCommand(id), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminDeleteFaqItem")
            .WithSummary("Deletes a question.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/reorder", async (IReadOnlyList<SortOrderItem> items, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ReorderFaqItemsCommand(items), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminReorderFaq")
            .WithSummary("Sets new positions: [{ id, sortOrder }]. Items not listed keep their position.")
            .Accepts<IReadOnlyList<SortOrderItem>>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>The same body serves create and update: section, question and answer in both languages, active flag.</summary>
public sealed record FaqItemRequest(FaqSection Section, string QuestionHe, string QuestionEn, string AnswerHe, string AnswerEn, bool IsActive)
{
    public CreateFaqItemCommand ToCreateCommand(Language language) =>
        new(Section, QuestionHe, QuestionEn, AnswerHe, AnswerEn, IsActive, language);

    public UpdateFaqItemCommand ToUpdateCommand(Guid id, Language language) =>
        new(id, Section, QuestionHe, QuestionEn, AnswerHe, AnswerEn, IsActive, language);
}
