namespace RacheliOstPhoto.MediaImport.Tests;

public class FileNameSortOrderTests
{
    [Theory]
    [InlineData("studio (7).jpg", 7)]
    [InlineData("studio (38).JPG", 38)]
    [InlineData("first birthday (1).jpeg", 1)]
    [InlineData("IMG_0042.png", 42)]
    [InlineData("DSC00012.jpg", 12)]
    [InlineData("photo-3.webp", 3)]
    [InlineData("PXL_20261021_101500.jpg", 101500)]
    public void TryGet_NumberedNames_ReturnTheNumber(string fileName, int expected)
    {
        Assert.Equal(expected, FileNameSortOrder.TryGet(fileName));
    }

    [Theory]
    [InlineData("IMG_1234 copy.jpg")]
    [InlineData("collage.jpg")]
    [InlineData("1234567890.jpg")]
    [InlineData("studio (x).jpg")]
    public void TryGet_NamesWithoutATrailingNumber_ReturnNull(string fileName)
    {
        Assert.Null(FileNameSortOrder.TryGet(fileName));
    }
}
