using FluentValidation;

namespace RacheliOstPhoto.Application.Common.Models;

/// <summary>One row of a reorder request: <c>[{ id, sortOrder }]</c>.</summary>
public sealed record SortOrderItem(Guid Id, int SortOrder);

/// <summary>Shared rules for every reorder command: at least one item, distinct ids, non-negative positions.</summary>
internal sealed class SortOrderItemsValidator : AbstractValidator<IReadOnlyList<SortOrderItem>>
{
    public SortOrderItemsValidator()
    {
        RuleFor(items => items)
            .NotEmpty().WithErrorCode("validation.required")
            .Must(items => items.Select(item => item.Id).Distinct().Count() == items.Count).WithErrorCode("validation.duplicate_ids");

        RuleForEach(items => items).ChildRules(item =>
        {
            item.RuleFor(x => x.Id).NotEmpty().WithErrorCode("validation.required");
            item.RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithErrorCode("validation.out_of_range");
        });
    }
}
