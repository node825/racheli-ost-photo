using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Faq;

public sealed record FaqItemDto(
    Guid Id,
    FaqSection Section,
    string Question,
    string Answer,
    string QuestionHe,
    string QuestionEn,
    string AnswerHe,
    string AnswerEn,
    int SortOrder,
    bool IsActive);

/// <summary>One FAQ section (before, during, after) with its items in order.</summary>
public sealed record FaqSectionDto(FaqSection Section, IReadOnlyList<FaqItemDto> Items);

internal static class FaqMappings
{
    public static FaqItemDto ToDto(this FaqItem item, Language language) =>
        new(
            item.Id,
            item.Section,
            language.Pick(item.QuestionHe, item.QuestionEn),
            language.Pick(item.AnswerHe, item.AnswerEn),
            item.QuestionHe,
            item.QuestionEn,
            item.AnswerHe,
            item.AnswerEn,
            item.SortOrder,
            item.IsActive);

    /// <summary>Groups items by section in the fixed section order, skipping empty sections.</summary>
    public static IReadOnlyList<FaqSectionDto> GroupBySection(IEnumerable<FaqItemDto> items) =>
        Enum.GetValues<FaqSection>()
            .Select(section => new FaqSectionDto(
                section,
                items.Where(item => item.Section == section).OrderBy(item => item.SortOrder).ToList()))
            .Where(section => section.Items.Count > 0)
            .ToList();
}
