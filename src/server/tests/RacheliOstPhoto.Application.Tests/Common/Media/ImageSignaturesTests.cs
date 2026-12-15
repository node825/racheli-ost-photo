using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Application.Tests.Common.Media;

/// <summary>The magic-byte check that guards uploads: it must trust the bytes, never the name or the declared type.</summary>
public class ImageSignaturesTests
{
    // Twelve bytes each, as the handler reads them: JFIF header, PNG signature plus IHDR length, RIFF + size + WEBP.
    private static readonly byte[] JpegHeader = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    private static readonly byte[] WebPHeader = [0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50];

    [Fact]
    public void Detect_RecognisesJpeg() => Assert.Equal(ImageSignatures.Jpeg, ImageSignatures.Detect(JpegHeader));

    [Fact]
    public void Detect_RecognisesPng() => Assert.Equal(ImageSignatures.Png, ImageSignatures.Detect(PngHeader));

    [Fact]
    public void Detect_RecognisesWebP() => Assert.Equal(ImageSignatures.WebP, ImageSignatures.Detect(WebPHeader));

    [Fact]
    public void Detect_TruncatedHeaders_ReturnNull()
    {
        Assert.Null(ImageSignatures.Detect(JpegHeader.AsSpan(0, 2)));
        Assert.Null(ImageSignatures.Detect(PngHeader.AsSpan(0, 4)));
        Assert.Null(ImageSignatures.Detect(WebPHeader.AsSpan(0, 8)));
        Assert.Null(ImageSignatures.Detect(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void Detect_UnknownHeaders_ReturnNull()
    {
        byte[] executable = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00];
        byte[] gif = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x00, 0x00];
        byte[] wave = [0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x41, 0x56, 0x45];

        Assert.Null(ImageSignatures.Detect(executable));
        Assert.Null(ImageSignatures.Detect(gif));
        Assert.Null(ImageSignatures.Detect(wave));
    }

    [Fact]
    public void Matches_WhenBytesAgreeWithTheDeclaredType_ReturnsTrue()
    {
        Assert.True(ImageSignatures.Matches(JpegHeader, "image/jpeg"));
        Assert.True(ImageSignatures.Matches(PngHeader, "image/png"));
        Assert.True(ImageSignatures.Matches(WebPHeader, "image/webp"));
        Assert.True(ImageSignatures.Matches(JpegHeader, "IMAGE/JPEG"));
    }

    [Fact]
    public void Matches_WhenBytesDisagreeWithTheDeclaredType_ReturnsFalse()
    {
        Assert.False(ImageSignatures.Matches(PngHeader, "image/jpeg"));
        Assert.False(ImageSignatures.Matches(JpegHeader, "image/webp"));
    }

    [Fact]
    public void Matches_WhenBytesAreNotAnImage_ReturnsFalseEvenForAnAllowedType()
    {
        byte[] text = [0x48, 0x65, 0x6C, 0x6C, 0x6F, 0x2C, 0x20, 0x77, 0x6F, 0x72, 0x6C, 0x64];

        Assert.False(ImageSignatures.Matches(text, "image/jpeg"));
        Assert.False(ImageSignatures.Matches(JpegHeader, null));
    }

    [Theory]
    [InlineData("image/jpeg", true)]
    [InlineData("image/png", true)]
    [InlineData("image/webp", true)]
    [InlineData("Image/PNG", true)]
    [InlineData("image/gif", false)]
    [InlineData("image/jpg", false)]
    [InlineData("application/octet-stream", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsAllowedContentType_AcceptsOnlyTheThreeFormats(string? contentType, bool expected) =>
        Assert.Equal(expected, ImageSignatures.IsAllowedContentType(contentType));

    [Fact]
    public void Limits_MatchTheSpecification()
    {
        Assert.Equal(20L * 1024 * 1024, ImageSignatures.MaxFileSizeBytes);
        Assert.Equal(10, ImageSignatures.MaxFilesPerUpload);
        Assert.Equal(12, ImageSignatures.HeaderLength);
    }
}
