using RacheliOstPhoto.Application.Photos;

namespace RacheliOstPhoto.Application.Tests.Photos;

/// <summary>A file name is stored only when it looks machine-generated; anything that could carry a child's name is dropped.</summary>
public class OriginalFileNamePolicyTests
{
    [Theory]
    [InlineData("IMG_1234.jpg", "IMG_1234.jpg")]
    [InlineData("DSC00012.JPG", "DSC00012.JPG")]
    [InlineData("photo (7).png", "photo (7).png")]
    [InlineData("image(3).jpeg", "image(3).jpeg")]
    [InlineData("PXL_20261021_101500.jpg", "PXL_20261021_101500.jpg")]
    [InlineData("P1000123.webp", "P1000123.webp")]
    [InlineData("  IMG_0001.jpg  ", "IMG_0001.jpg")]
    public void Keep_MachineGeneratedNames_AreStored(string fileName, string expected) =>
        Assert.Equal(expected, OriginalFileNamePolicy.Keep(fileName));

    [Theory]
    [InlineData("pictures/IMG_0002.jpg", "IMG_0002.jpg")]
    [InlineData("C:\\Users\\parent\\Pictures\\IMG_0003.jpg", "IMG_0003.jpg")]
    public void Keep_StripsAnyClientPath(string fileName, string expected) =>
        Assert.Equal(expected, OriginalFileNamePolicy.Keep(fileName));

    [Theory]
    [InlineData("noa.jpg")]
    [InlineData("noa-birthday-2026.jpg")]
    [InlineData("Noa Levi 2024.jpg")]
    [InlineData("yonatan (3).jpg")]
    [InlineData("family.webp")]
    [InlineData("1234abc.jpg")]
    [InlineData("IMG_1234 copy.jpg")]
    [InlineData(".jpg")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Keep_NamesThatCouldIdentifyAChild_AreDropped(string? fileName) =>
        Assert.Null(OriginalFileNamePolicy.Keep(fileName));
}
