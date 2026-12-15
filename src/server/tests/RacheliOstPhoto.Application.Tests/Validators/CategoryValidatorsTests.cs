using RacheliOstPhoto.Application.Categories.Commands;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>Category commands and the slug query: slug format, bilingual names, description limits, reorder rows.</summary>
public sealed class CategoryValidatorsTests
{
    private readonly CreateCategoryValidator _create = new();
    private readonly UpdateCategoryValidator _update = new();

    [Fact]
    public void Create_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_create, Create());

    [Theory]
    [InlineData("outdoor")]
    [InlineData("first-birthday")]
    [InlineData("a1-b2-c3")]
    [InlineData("x")]
    public void Create_WellFormedSlug_Passes(string slug) =>
        ValidatorAssert.Passes(_create, Create(slug: slug));

    [Theory]
    [InlineData("")]
    [InlineData("Outdoor")]
    [InlineData("first birthday")]
    [InlineData("first_birthday")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("double--hyphen")]
    public void Create_MalformedSlug_IsInvalid(string slug) =>
        ValidatorAssert.Fails(_create, Create(slug: slug), "Slug", "category.slug.invalid");

    [Fact]
    public void Create_NonAsciiSlug_IsInvalid() =>
        ValidatorAssert.Fails(_create, Create(slug: "caf" + (char)0xE9), "Slug", "category.slug.invalid");

    [Fact]
    public void Create_SlugAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(slug: new string('s', Slugs.MaxLength)));

    [Fact]
    public void Create_SlugOneOverTheLimit_IsInvalid() =>
        ValidatorAssert.Fails(_create, Create(slug: new string('s', Slugs.MaxLength + 1)), "Slug", "category.slug.invalid");

    [Theory]
    [InlineData("NameHe")]
    [InlineData("NameEn")]
    public void Create_EmptyName_IsRequired(string property)
    {
        var command = property == "NameHe" ? Create(nameHe: string.Empty) : Create(nameEn: string.Empty);

        ValidatorAssert.Fails(_create, command, property, "validation.required");
    }

    [Fact]
    public void Create_NameAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_create, Create(nameHe: new string('n', Category.NameMaxLength), nameEn: new string('n', Category.NameMaxLength)));

    [Fact]
    public void Create_NameOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(nameEn: new string('n', Category.NameMaxLength + 1)), "NameEn", "validation.too_long");

    [Fact]
    public void Create_EmptyDescription_IsAllowed() =>
        ValidatorAssert.Passes(_create, Create(descriptionHe: string.Empty, descriptionEn: string.Empty));

    [Fact]
    public void Create_DescriptionOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_create, Create(descriptionHe: new string('d', Category.DescriptionMaxLength + 1)), "DescriptionHe", "validation.too_long");

    [Fact]
    public void Update_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_update, Update());

    [Fact]
    public void Update_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(id: Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Update_EmptyName_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(nameHe: " "), "NameHe", "validation.required");

    [Fact]
    public void Update_DescriptionOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_update, Update(descriptionEn: new string('d', Category.DescriptionMaxLength + 1)), "DescriptionEn", "validation.too_long");

    [Fact]
    public void Delete_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new DeleteCategoryValidator(), new DeleteCategoryCommand(Guid.Empty), "Id", "validation.required");

    [Fact]
    public void SetActive_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new SetCategoryActiveValidator(), new SetCategoryActiveCommand(Guid.Empty, true, Language.He), "Id", "validation.required");

    [Fact]
    public void SetActive_RealId_Passes() =>
        ValidatorAssert.Passes(new SetCategoryActiveValidator(), new SetCategoryActiveCommand(Guid.CreateVersion7(), false, Language.He));

    [Fact]
    public void Reorder_DistinctIdsWithNonNegativePositions_Pass() =>
        ValidatorAssert.Passes(new ReorderCategoriesValidator(), new ReorderCategoriesCommand([new SortOrderItem(Guid.CreateVersion7(), 0), new SortOrderItem(Guid.CreateVersion7(), 1)]));

    [Fact]
    public void Reorder_EmptyList_IsRequired() =>
        ValidatorAssert.Fails(new ReorderCategoriesValidator(), new ReorderCategoriesCommand([]), "Items", "validation.required");

    [Fact]
    public void Reorder_DuplicateIds_AreRejected()
    {
        var id = Guid.CreateVersion7();

        ValidatorAssert.Fails(new ReorderCategoriesValidator(), new ReorderCategoriesCommand([new SortOrderItem(id, 0), new SortOrderItem(id, 1)]), "Items", "validation.duplicate_ids");
    }

    [Fact]
    public void Reorder_NegativePosition_IsOutOfRange_AndNamesTheRow() =>
        ValidatorAssert.Fails(new ReorderCategoriesValidator(), new ReorderCategoriesCommand([new SortOrderItem(Guid.CreateVersion7(), 0), new SortOrderItem(Guid.CreateVersion7(), -1)]), "Items[1].SortOrder", "validation.out_of_range");

    [Fact]
    public void Reorder_EmptyIdInARow_IsRequired() =>
        ValidatorAssert.Fails(new ReorderCategoriesValidator(), new ReorderCategoriesCommand([new SortOrderItem(Guid.Empty, 0)]), "Items[0].Id", "validation.required");

    [Theory]
    [InlineData("outdoor")]
    [InlineData("first-birthday")]
    public void GetBySlug_WellFormedSlug_Passes(string slug) =>
        ValidatorAssert.Passes(new GetCategoryBySlugValidator(), new GetCategoryBySlugQuery(slug, Language.He));

    [Theory]
    [InlineData("")]
    [InlineData("Outdoor")]
    [InlineData("../etc")]
    public void GetBySlug_MalformedSlug_IsInvalid(string slug) =>
        ValidatorAssert.Fails(new GetCategoryBySlugValidator(), new GetCategoryBySlugQuery(slug, Language.He), "Slug", "category.slug.invalid");

    private static CreateCategoryCommand Create(
        string slug = "outdoor",
        string nameHe = "Name He",
        string nameEn = "Name En",
        string descriptionHe = "Desc He",
        string descriptionEn = "Desc En") =>
        new(slug, nameHe, nameEn, descriptionHe, descriptionEn, IsActive: true, IsListed: true, Language.He);

    private static UpdateCategoryCommand Update(
        Guid? id = null,
        string nameHe = "Name He",
        string nameEn = "Name En",
        string descriptionHe = "Desc He",
        string descriptionEn = "Desc En") =>
        new(id ?? Guid.CreateVersion7(), nameHe, nameEn, descriptionHe, descriptionEn, IsListed: true, CoverPhotoId: null, Language.He);
}
