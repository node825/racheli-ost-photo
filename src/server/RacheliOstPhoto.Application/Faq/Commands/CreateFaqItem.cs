using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Faq.Commands;

public sealed record CreateFaqItemCommand(
    FaqSection Section,
    string QuestionHe,
    string QuestionEn,
    string AnswerHe,
    string AnswerEn,
    bool IsActive,
    Language Language) : IRequest<Result<FaqItemDto>>;

internal sealed class CreateFaqItemValidator : AbstractValidator<CreateFaqItemCommand>
{
    public CreateFaqItemValidator()
    {
        RuleFor(command => command.Section).IsInEnum().WithErrorCode("validation.invalid_option");
        this.ApplyFaqTextRules(c => c.QuestionHe, c => c.QuestionEn, c => c.AnswerHe, c => c.AnswerEn);
    }
}

internal sealed class CreateFaqItemHandler(IFaqItemRepository faqItems, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateFaqItemCommand, Result<FaqItemDto>>
{
    public async Task<Result<FaqItemDto>> Handle(CreateFaqItemCommand request, CancellationToken cancellationToken)
    {
        var existing = await faqItems.GetAllAsync(cancellationToken);
        var inSection = existing.Where(item => item.Section == request.Section).ToList();
        var sortOrder = inSection.Count == 0 ? 0 : inSection.Max(item => item.SortOrder) + 1;

        var item = FaqItem.Create(request.Section, request.QuestionHe, request.QuestionEn, request.AnswerHe, request.AnswerEn, sortOrder, request.IsActive);

        faqItems.Add(item);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(item.ToDto(request.Language));
    }
}

/// <summary>Question and answer length rules shared by create and update.</summary>
internal static class FaqRules
{
    public static void ApplyFaqTextRules<T>(
        this AbstractValidator<T> validator,
        Func<T, string> questionHe,
        Func<T, string> questionEn,
        Func<T, string> answerHe,
        Func<T, string> answerEn)
    {
        validator.RuleFor(command => questionHe(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(FaqItem.QuestionMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("questionHe");
        validator.RuleFor(command => questionEn(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(FaqItem.QuestionMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("questionEn");
        validator.RuleFor(command => answerHe(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(FaqItem.AnswerMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("answerHe");
        validator.RuleFor(command => answerEn(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(FaqItem.AnswerMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("answerEn");
    }
}
