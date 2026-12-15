using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Faq;

/// <summary>One question and answer pair in both languages, grouped by <see cref="FaqSection"/>.</summary>
public sealed class FaqItem : Entity
{
    public const int QuestionMaxLength = 200;
    public const int AnswerMaxLength = 2000;

    private FaqItem()
    {
        // EF Core materialisation.
    }

    private FaqItem(
        FaqSection section,
        string questionHe,
        string questionEn,
        string answerHe,
        string answerEn,
        int sortOrder,
        bool isActive)
    {
        Section = section;
        QuestionHe = questionHe;
        QuestionEn = questionEn;
        AnswerHe = answerHe;
        AnswerEn = answerEn;
        SortOrder = sortOrder;
        IsActive = isActive;
    }

    public FaqSection Section { get; private set; }

    public string QuestionHe { get; private set; } = string.Empty;

    public string QuestionEn { get; private set; } = string.Empty;

    public string AnswerHe { get; private set; } = string.Empty;

    public string AnswerEn { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }

    public bool IsActive { get; private set; }

    public static FaqItem Create(
        FaqSection section,
        string questionHe,
        string questionEn,
        string answerHe,
        string answerEn,
        int sortOrder,
        bool isActive = true) =>
        new(
            section,
            Ensure.NotEmpty(questionHe, nameof(questionHe), QuestionMaxLength),
            Ensure.NotEmpty(questionEn, nameof(questionEn), QuestionMaxLength),
            Ensure.NotEmpty(answerHe, nameof(answerHe), AnswerMaxLength),
            Ensure.NotEmpty(answerEn, nameof(answerEn), AnswerMaxLength),
            Ensure.NotNegative(sortOrder, nameof(sortOrder)),
            isActive);

    public void Update(FaqSection section, string questionHe, string questionEn, string answerHe, string answerEn)
    {
        Section = section;
        QuestionHe = Ensure.NotEmpty(questionHe, nameof(questionHe), QuestionMaxLength);
        QuestionEn = Ensure.NotEmpty(questionEn, nameof(questionEn), QuestionMaxLength);
        AnswerHe = Ensure.NotEmpty(answerHe, nameof(answerHe), AnswerMaxLength);
        AnswerEn = Ensure.NotEmpty(answerEn, nameof(answerEn), AnswerMaxLength);
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetSortOrder(int sortOrder) => SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));
}
