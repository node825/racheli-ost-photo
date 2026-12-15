namespace RacheliOstPhoto.MediaImport.Tests;

public class PrefixMapTests
{
    [Fact]
    public void Resolve_LongestMatchingPrefixWins_RegardlessOfDeclarationOrder()
    {
        var map = new PrefixMap("family", [new PrefixMapping("studio", "studio"), new PrefixMapping("studio outdoor", "outdoor")]);

        Assert.Equal("outdoor", map.Resolve("studio outdoor (3).jpg"));
        Assert.Equal("studio", map.Resolve("studio (3).jpg"));
        Assert.Equal("outdoor", map.Prefixes[0].Slug);
    }

    [Fact]
    public void Resolve_NoPrefixMatches_ReturnsFallback()
    {
        var map = new PrefixMap("family", [new PrefixMapping("studio", "studio")]);

        Assert.Equal("family", map.Resolve("IMG_1234 copy.jpg"));
        Assert.Equal("family", map.Resolve("my studio.jpg"));
    }

    [Fact]
    public void Resolve_IgnoresCase()
    {
        var map = new PrefixMap("family", [new PrefixMapping("Studio", "studio")]);

        Assert.Equal("studio", map.Resolve("STUDIO (1).JPG"));
    }

    [Theory]
    [InlineData("studio (12).jpg", true)]
    [InlineData("studio 12.JPG", true)]
    [InlineData("studio_7.png", true)]
    [InlineData("studio.jpg", false)]
    [InlineData("studio noa (3).jpg", false)]
    [InlineData("studio (3) copy.jpg", false)]
    [InlineData("IMG_1234.jpg", false)]
    public void IsNumberedCategoryFile_KeepsOnlyPrefixPlusNumber(string fileName, bool expected)
    {
        var map = new PrefixMap("family", [new PrefixMapping("studio", "studio")]);

        Assert.Equal(expected, map.IsNumberedCategoryFile(fileName));
    }

    [Fact]
    public void Constructor_RejectsEmptyPrefixOrSlug()
    {
        Assert.Throws<InvalidDataException>(() => new PrefixMap("family", [new PrefixMapping(string.Empty, "studio")]));
        Assert.Throws<InvalidDataException>(() => new PrefixMap("family", [new PrefixMapping("studio", " ")]));
    }

    [Fact]
    public void Load_RealMappingFile_MapsTheFourPrefixesAndFallsBackToFamily()
    {
        var map = PrefixMap.Load(RepositoryPaths.MapFile);

        Assert.Equal("family", map.FallbackSlug);
        Assert.Equal(4, map.Prefixes.Count);
        Assert.Equal(["chalaka", "first-birthday", "outdoor", "studio"], map.Prefixes.Select(mapping => mapping.Slug).Order(StringComparer.Ordinal));

        // The prefixes themselves are Hebrew and stay in the seed file; every one must route a numbered file to its slug.
        foreach (var mapping in map.Prefixes)
        {
            Assert.Equal(mapping.Slug, map.Resolve(mapping.Prefix + " (12).jpg"));
        }

        Assert.Equal("family", map.Resolve("IMG_4521 copy.jpg"));
    }

    [Fact]
    public void Load_InvalidJson_ThrowsInvalidData()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".json");
        File.WriteAllText(path, "{ not json");

        try
        {
            Assert.Throws<InvalidDataException>(() => PrefixMap.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
