using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Faq.Commands;

public sealed record UpdateFaqItemCommand(
    Guid Id,
    FaqSection Section,
    string QuestionHe,
    string QuestionEn,
    string AnswerHe,
    string AnswerEn,
    bool IsActive,
    Language Language) : IRequest<Result<FaqItemDto>>;

internal sealed class UpdateFaqItemValidator : AbstractValidator<UpdateFaqItemCommand>
{
    public UpdateFaqItemValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.Section).IsInEnum().WithErrorCode("validation.invalid_option");
        this.ApplyFaqTextRules(c => c.QuestionHe, c => c.QuestionEn, c => c.AnswerHe, c => c.AnswerEn);
    }
}

internal sealed class UpdateFaqItemHandler(IFaqItemRepository faqItems, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateFaqItemCommand, Result<FaqItemDto>>
{
    public async Task<Result<FaqItemDto>> Handle(UpdateFaqItemCommand request, CancellationToken cancellationToken)
    {
        var item = await faqItems.GetByIdAsync(request.Id, cancellationToken);
        if (item is null)
        {
            return Result.Failure<FaqItemDto>(FaqErrors.NotFound);
        }

        item.Update(request.Section, request.QuestionHe, request.QuestionEn, request.AnswerHe, request.AnswerEn);
        item.SetActive(request.IsActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(item.ToDto(request.Language));
    }
}
