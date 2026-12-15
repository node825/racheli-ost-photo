using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Photos.Commands;
using RacheliOstPhoto.Application.Photos.Queries;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>Upload limits (count, size, type), photo edits, publish/delete ids, reorder rows and the photo queries.</summary>
public sealed class PhotoValidatorsTests
{
    private static readonly Guid CategoryId = Guid.CreateVersion7();

    private readonly UploadPhotosValidator _upload = new();
    private readonly UpdatePhotoValidator _update = new();

    [Fact]
    public void Upload_OneGoodFile_Passes() =>
        ValidatorAssert.Passes(_upload, Upload(File()));

    [Fact]
    public void Upload_TenFiles_PassTheCountRule() =>
        ValidatorAssert.Passes(_upload, Upload(Files(ImageSignatures.MaxFilesPerUpload)));

    [Fact]
    public void Upload_ElevenFiles_FailTheCountRule() =>
        ValidatorAssert.Fails(_upload, Upload(Files(ImageSignatures.MaxFilesPerUpload + 1)), "Files", "photo.files.count_invalid");

    [Fact]
    public void Upload_NoFiles_FailTheCountRule() =>
        ValidatorAssert.Fails(_upload, Upload(), "Files", "photo.files.count_invalid");

    [Fact]
    public void Upload_NullFiles_IsRequired_AndStopsThere()
    {
        var result = _upload.Validate(new UploadPhotosCommand(CategoryId, null!, Language.He));

        var error = Assert.Single(result.Errors);
        Assert.Equal("Files", error.PropertyName);
        Assert.Equal("validation.required", error.ErrorCode);
    }

    [Fact]
    public void Upload_EmptyCategoryId_IsRequired() =>
        ValidatorAssert.Fails(_upload, new UploadPhotosCommand(Guid.Empty, [File()], Language.He), "CategoryId", "validation.required");

    [Theory]
    [InlineData(ImageSignatures.Jpeg)]
    [InlineData(ImageSignatures.Png)]
    [InlineData(ImageSignatures.WebP)]
    public void Upload_SupportedContentType_Passes(string contentType) =>
        ValidatorAssert.Passes(_upload, Upload(File(contentType: contentType)));

    [Theory]
    [InlineData("image/gif")]
    [InlineData("application/octet-stream")]
    [InlineData("")]
    [InlineData(null)]
    public void Upload_UnsupportedContentType_NamesTheFile(string? contentType) =>
        ValidatorAssert.Fails(_upload, Upload(File(), File(contentType: contentType!)), "Files[1].ContentType", "photo.file.unsupported_type");

    [Fact]
    public void Upload_FileAtTheSizeLimit_Passes() =>
        ValidatorAssert.Passes(_upload, Upload(File(length: ImageSignatures.MaxFileSizeBytes)));

    [Fact]
    public void Upload_FileOneByteOverTheLimit_IsTooLarge() =>
        ValidatorAssert.Fails(_upload, Upload(File(length: ImageSignatures.MaxFileSizeBytes + 1)), "Files[0].Length", "photo.file.too_large");

    [Fact]
    public void Upload_EmptyFile_IsRejected() =>
        ValidatorAssert.Fails(_upload, Upload(File(length: 0)), "Files[0].Length", "photo.file.empty");

    [Fact]
    public void Upload_FileWithoutAName_IsRequired() =>
        ValidatorAssert.Fails(_upload, Upload(File(fileName: string.Empty)), "Files[0].FileName", "validation.required");

    [Fact]
    public void Upload_FileNameOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_upload, Upload(File(fileName: new string('f', Photo.FileNameMaxLength + 1))), "Files[0].FileName", "validation.too_long");

    [Fact]
    public void Update_ValidCommand_Passes() =>
        ValidatorAssert.Passes(_update, Update());

    [Fact]
    public void Update_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(id: Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Update_EmptyCategoryId_IsRequired() =>
        ValidatorAssert.Fails(_update, Update(categoryId: Guid.Empty), "CategoryId", "validation.required");

    [Fact]
    public void Update_EmptyAltTexts_AreAllowed() =>
        ValidatorAssert.Passes(_update, Update(altHe: string.Empty, altEn: string.Empty));

    [Fact]
    public void Update_AltAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_update, Update(altHe: new string('a', Photo.AltMaxLength)));

    [Theory]
    [InlineData("AltHe")]
    [InlineData("AltEn")]
    public void Update_AltOneOverTheLimit_IsTooLong(string property)
    {
        var tooLong = new string('a', Photo.AltMaxLength + 1);
        var command = property == "AltHe" ? Update(altHe: tooLong) : Update(altEn: tooLong);

        ValidatorAssert.Fails(_update, command, property, "validation.too_long");
    }

    [Fact]
    public void SetPublished_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new SetPhotoPublishedValidator(), new SetPhotoPublishedCommand(Guid.Empty, true, Language.He), "Id", "validation.required");

    [Fact]
    public void SetPublished_RealId_Passes() =>
        ValidatorAssert.Passes(new SetPhotoPublishedValidator(), new SetPhotoPublishedCommand(Guid.CreateVersion7(), false, Language.He));

    [Fact]
    public void Delete_EmptyId_IsRequired() =>
        ValidatorAssert.Fails(new DeletePhotoValidator(), new DeletePhotoCommand(Guid.Empty), "Id", "validation.required");

    [Fact]
    public void Reorder_ValidRows_Pass() =>
        ValidatorAssert.Passes(new ReorderPhotosValidator(), new ReorderPhotosCommand([new SortOrderItem(Guid.CreateVersion7(), 3)]));

    [Fact]
    public void Reorder_DuplicateIds_AreRejected()
    {
        var id = Guid.CreateVersion7();

        ValidatorAssert.Fails(new ReorderPhotosValidator(), new ReorderPhotosCommand([new SortOrderItem(id, 0), new SortOrderItem(id, 1)]), "Items", "validation.duplicate_ids");
    }

    [Fact]
    public void Reorder_NegativePosition_IsOutOfRange() =>
        ValidatorAssert.Fails(new ReorderPhotosValidator(), new ReorderPhotosCommand([new SortOrderItem(Guid.CreateVersion7(), -5)]), "Items[0].SortOrder", "validation.out_of_range");

    [Fact]
    public void AdminQuery_NoSlugAndKnownStatus_Passes() =>
        ValidatorAssert.Passes(new GetAdminPhotosValidator(), AdminQuery(null, PhotoStatusFilter.Unpublished));

    [Fact]
    public void AdminQuery_WellFormedSlug_Passes() =>
        ValidatorAssert.Passes(new GetAdminPhotosValidator(), AdminQuery("outdoor", PhotoStatusFilter.All));

    [Fact]
    public void AdminQuery_MalformedSlug_IsInvalid() =>
        ValidatorAssert.Fails(new GetAdminPhotosValidator(), AdminQuery("Not A Slug", PhotoStatusFilter.All), "CategorySlug", "category.slug.invalid");

    [Fact]
    public void AdminQuery_UnknownStatus_IsAnInvalidOption() =>
        ValidatorAssert.Fails(new GetAdminPhotosValidator(), AdminQuery(null, (PhotoStatusFilter)7), "Status", "validation.invalid_option");

    [Theory]
    [InlineData(null)]
    [InlineData("outdoor")]
    public void PublicQuery_NullOrWellFormedSlug_Passes(string? slug) =>
        ValidatorAssert.Passes(new GetPublishedPhotosValidator(), new GetPublishedPhotosQuery(slug, new Paging(), Language.He));

    [Theory]
    [InlineData("")]
    [InlineData("Outdoor")]
    public void PublicQuery_MalformedSlug_IsInvalid(string slug) =>
        ValidatorAssert.Fails(new GetPublishedPhotosValidator(), new GetPublishedPhotosQuery(slug, new Paging(), Language.He), "CategorySlug", "category.slug.invalid");

    private static UploadedFile File(string fileName = "IMG_0001.jpg", string contentType = ImageSignatures.Jpeg, long length = 1024) =>
        new(fileName, contentType, length, () => Stream.Null);

    private static UploadedFile[] Files(int count) =>
        Enumerable.Range(0, count).Select(_ => File()).ToArray();

    private static UploadPhotosCommand Upload(params UploadedFile[] files) =>
        new(CategoryId, files, Language.He);

    private static UpdatePhotoCommand Update(Guid? id = null, string altHe = "Alt He", string altEn = "Alt En", Guid? categoryId = null) =>
        new(id ?? Guid.CreateVersion7(), altHe, altEn, categoryId ?? CategoryId, TakenAt: null, IsFeatured: false, Language.He);

    private static GetAdminPhotosQuery AdminQuery(string? slug, PhotoStatusFilter status) =>
        new(slug, status, new Paging(), Sort: null, Language.He);
}
