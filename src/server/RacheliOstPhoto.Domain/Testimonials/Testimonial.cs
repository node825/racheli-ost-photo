using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Testimonials;

/// <summary>A parent's quote, optionally linked to one of the photos. Shown only when published.</summary>
public sealed class Testimonial : Entity
{
    public const int AuthorNameMaxLength = 80;
    public const int TextMaxLength = 1000;

    private Testimonial()
    {
        // EF Core materialisation.
    }

    private Testimonial(string authorName, string textHe, string textEn, Guid? photoId, int sortOrder, bool isPublished)
    {
        AuthorName = authorName;
        TextHe = textHe;
        TextEn = textEn;
        PhotoId = photoId;
        SortOrder = sortOrder;
        IsPublished = isPublished;
    }

    public string AuthorName { get; private set; } = string.Empty;

    public string TextHe { get; private set; } = string.Empty;

    public string TextEn { get; private set; } = string.Empty;

    public Guid? PhotoId { get; private set; }

    public bool IsPublished { get; private set; }

    public int SortOrder { get; private set; }

    public static Testimonial Create(
        string authorName,
        string textHe,
        string textEn,
        Guid? photoId,
        int sortOrder,
        bool isPublished = false) =>
        new(
            Ensure.NotEmpty(authorName, nameof(authorName), AuthorNameMaxLength),
            Ensure.NotEmpty(textHe, nameof(textHe), TextMaxLength),
            Ensure.NotEmpty(textEn, nameof(textEn), TextMaxLength),
            photoId,
            Ensure.NotNegative(sortOrder, nameof(sortOrder)),
            isPublished);

    public void Update(string authorName, string textHe, string textEn, Guid? photoId)
    {
        AuthorName = Ensure.NotEmpty(authorName, nameof(authorName), AuthorNameMaxLength);
        TextHe = Ensure.NotEmpty(textHe, nameof(textHe), TextMaxLength);
        TextEn = Ensure.NotEmpty(textEn, nameof(textEn), TextMaxLength);
        PhotoId = photoId;
    }

    public void SetPublished(bool isPublished) => IsPublished = isPublished;

    public void SetSortOrder(int sortOrder) => SortOrder = Ensure.NotNegative(sortOrder, nameof(sortOrder));
}
