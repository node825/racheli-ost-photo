using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Faq.Commands;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>FAQ items: the section must be a real member and all four texts are required within their limits.</summary>
public sealed class FaqValidatorsTests
{
    private readonly CreateFaqItemValidator _create = new();
    private readonly UpdateFaqItemValidator _update = new();

    [Fact]
    public void Create_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_create, Create());

    [Theory]
    [InlineData(FaqSection.Before)]
    [InlineData(FaqSection.During)]
    [InlineData(FaqSection.After)]
    public void Create_EverySection_Passes(FaqSection section) =>
        ValidatorAssert.Passes(_create, Create(section: section));

    [Fact]
    public void Create_UnknownSection_IsAnInvalidOption() =>
        ValidatorAssert.Fails(_create, Create(section: (FaqSection)9), "Section", "validation.invalid_option");

    [Theory]
    [InlineData("questionHe")]
    [InlineData("questionEn")]
    [InlineData("answerHe")]
    [InlineData("answerEn")]
    public void Create_EmptyText_IsRequired(string property)
    {
        var command = property switch
        {
            "questionHe" => Create(questionHe: string.Empty),
            "questionEn" => Create(questionEn: string.Empty),
            "answerHe" => Create(answerHe: string.Empty),
            _ => Create(answerEn: string.Empty),
        };

        ValidatorAssert.Fails(_create, command, property, "validation.required");
    }

    [Fact]
    public void Create_QuestionAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(questionHe: new string('q', FaqItem.QuestionMaxLength)));

    [Fact]
    public void Create_QuestionOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(questionEn: new string('q', FaqItem.QuestionMaxLength + 1)), "questionEn", "validation.too_long");

    [Fact]
    public void Create_AnswerAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(answerEn: new string('a', FaqItem.AnswerMaxLength)));

    [Fact]
    public void Create_AnswerOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(answerHe: new string('a', FaqItem.AnswerMaxLength + 1)), "answerHe", "validation.too_long");

    [Fact]
    public void Update_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_update, Update());

    [Fact]
    public void Update_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(id: Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Update_UnknownSection_IsAnInvalidOption() =>
        ValidatorAssert.Fails(_update, Update(section: (FaqSection)9), "Section", "validation.invalid_option");

    [Fact]
    public void Update_SharesTheTextRulesWithCreate() =>
        ValidatorAssert.Fails(_update, Update(answerHe: string.Empty), "answerHe", "validation.required");

    [Fact]
    public void Delete_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new DeleteFaqItemValidator(), new DeleteFaqItemCommand(Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Reorder_EmptyList_IsRequired() =>
        ValidatorAssert.Fails(new ReorderFaqItemsValidator(), new ReorderFaqItemsCommand([]), "Items", "validation.required");

    [Fact]
    public void Reorder_ValidRows_Pass() =>
        ValidatorAssert.Passes(new ReorderFaqItemsValidator(), new ReorderFaqItemsCommand([new SortOrderItem(Guid.CreateVersion7(), 0), new SortOrderItem(Guid.CreateVersion7(), 1)]));

    private static CreateFaqItemCommand Create(
        FaqSection section = FaqSection.Before,
        string questionHe = "Question He",
        string questionEn = "Question En",
        string answerHe = "Answer He",
        string answerEn = "Answer En") =>
        new(section, questionHe, questionEn, answerHe, answerEn, IsActive: true, Language.He);

    private static UpdateFaqItemCommand Update(Guid? id = null, FaqSection section = FaqSection.During, string answerHe = "Answer He") =>
        new(id ?? Guid.CreateVersion7(), section, "Question He", "Question En", answerHe, "Answer En", IsActive: true, Language.He);
}
