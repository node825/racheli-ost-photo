using RacheliOstPhoto.Application.Testimonials.Commands;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>Testimonials: author and both texts are required within their limits; the sort order cannot be negative.</summary>
public sealed class TestimonialValidatorsTests
{
    private readonly CreateTestimonialValidator _create = new();
    private readonly UpdateTestimonialValidator _update = new();

    [Fact]
    public void Create_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_create, Create());

    [Fact]
    public void Create_WithAPhoto_Passes() =>
        ValidatorAssert.Passes(_create, Create() with { PhotoId = Guid.CreateVersion7() });

    [Fact]
    public void Create_EmptyAuthor_IsRequired() =>
        ValidatorAssert.Fails(_create, Create(authorName: string.Empty), "AuthorName", "validation.required");

    [Fact]
    public void Create_AuthorAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(authorName: new string('a', Testimonial.AuthorNameMaxLength)));

    [Fact]
    public void Create_AuthorOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(authorName: new string('a', Testimonial.AuthorNameMaxLength + 1)), "AuthorName", "validation.too_long");

    [Theory]
    [InlineData("TextHe")]
    [InlineData("TextEn")]
    public void Create_EmptyText_IsRequired(string property)
    {
        var command = property == "TextHe" ? Create(textHe: string.Empty) : Create(textEn: string.Empty);

        ValidatorAssert.Fails(_create, command, property, "validation.required");
    }

    [Fact]
    public void Create_TextAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(textHe: new string('t', Testimonial.TextMaxLength)));

    [Fact]
    public void Create_TextOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(textEn: new string('t', Testimonial.TextMaxLength + 1)), "TextEn", "validation.too_long");

    [Fact]
    public void Update_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_update, Update());

    [Fact]
    public void Update_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(id: Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Update_SortOrderZero_Passes() =>
        ValidatorAssert.Passes(_update, Update(sortOrder: 0));

    [Fact]
    public void Update_NegativeSortOrder_IsOutOfRange() =>
        ValidatorAssert.Fails(_update, Update(sortOrder: -1), "SortOrder", "validation.out_of_range");

    [Fact]
    public void Update_TextOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_update, Update(textHe: new string('t', Testimonial.TextMaxLength + 1)), "TextHe", "validation.too_long");

    [Fact]
    public void Delete_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new DeleteTestimonialValidator(), new DeleteTestimonialCommand(Guid.Empty), "Id", "validation.required");

    [Fact]
    public void SetPublished_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new SetTestimonialPublishedValidator(), new SetTestimonialPublishedCommand(Guid.Empty, true, Language.He), "Id", "validation.required");

    [Fact]
    public void SetPublished_RealId_Passes() =>
        ValidatorAssert.Passes(new SetTestimonialPublishedValidator(), new SetTestimonialPublishedCommand(Guid.CreateVersion7(), true, Language.He));

    private static CreateTestimonialCommand Create(string authorName = "Happy Parent", string textHe = "Text He", string textEn = "Text En") =>
        new(authorName, textHe, textEn, PhotoId: null, IsPublished: false, Language.He);

    private static UpdateTestimonialCommand Update(Guid? id = null, string textHe = "Text He", int sortOrder = 2) =>
        new(id ?? Guid.CreateVersion7(), "Happy Parent", textHe, "Text En", PhotoId: null, sortOrder, Language.He);
}
