using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests.Common;

/// <summary>The argument guards entities use. A failed guard is a bug, so it throws rather than returning a Result.</summary>
public class EnsureTests
{
    [Fact]
    public void NotEmpty_Text_TrimsAndReturnsTheValue()
    {
        Assert.Equal("Dana", Ensure.NotEmpty("  Dana  ", "name", 10));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NotEmpty_Text_RejectsMissingValues(string? value)
    {
        var exception = Assert.Throws<DomainException>(() => Ensure.NotEmpty(value, "name", 10));

        Assert.Contains("name", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NotEmpty_Text_MeasuresTheLengthAfterTrimming()
    {
        Assert.Equal("abcde", Ensure.NotEmpty("  abcde  ", "name", 5));
        Assert.Throws<DomainException>(() => Ensure.NotEmpty("abcdef", "name", 5));
    }

    [Fact]
    public void Text_StoresMissingValuesAsEmptyString()
    {
        Assert.Equal(string.Empty, Ensure.Text(null, "about", 10));
        Assert.Equal(string.Empty, Ensure.Text("   ", "about", 10));
        Assert.Equal("hello", Ensure.Text(" hello ", "about", 10));
        Assert.Throws<DomainException>(() => Ensure.Text("too long text", "about", 5));
    }

    [Fact]
    public void OptionalText_StoresMissingValuesAsNull()
    {
        Assert.Null(Ensure.OptionalText(null, "email", 10));
        Assert.Null(Ensure.OptionalText("   ", "email", 10));
        Assert.Equal("a@b.c", Ensure.OptionalText(" a@b.c ", "email", 10));
        Assert.Throws<DomainException>(() => Ensure.OptionalText("too long text", "email", 5));
    }

    [Fact]
    public void NotEmpty_Guid_RejectsTheEmptyGuid()
    {
        var id = Guid.NewGuid();

        Assert.Equal(id, Ensure.NotEmpty(id, "id"));
        Assert.Throws<DomainException>(() => Ensure.NotEmpty(Guid.Empty, "id"));
    }

    [Fact]
    public void NotNegative_AllowsZero_RejectsBelow()
    {
        Assert.Equal(0, Ensure.NotNegative(0, "sortOrder"));
        Assert.Equal(9, Ensure.NotNegative(9, "sortOrder"));
        Assert.Throws<DomainException>(() => Ensure.NotNegative(-1, "sortOrder"));
    }

    [Fact]
    public void Positive_Int_RejectsZeroAndBelow()
    {
        Assert.Equal(1, Ensure.Positive(1, "width"));
        Assert.Throws<DomainException>(() => Ensure.Positive(0, "width"));
        Assert.Throws<DomainException>(() => Ensure.Positive(-5, "width"));
    }

    [Fact]
    public void Positive_Long_RejectsZeroAndBelow()
    {
        Assert.Equal(1L, Ensure.Positive(1L, "sizeBytes"));
        Assert.Throws<DomainException>(() => Ensure.Positive(0L, "sizeBytes"));
        Assert.Throws<DomainException>(() => Ensure.Positive(-1L, "sizeBytes"));
    }

    [Theory]
    [InlineData("#c94c73", "#C94C73")]
    [InlineData("#C94C73", "#C94C73")]
    [InlineData("#eEe3E0", "#EEE3E0")]
    [InlineData("#000000", "#000000")]
    public void ColorHex_NormalisesToUpperCase(string input, string expected)
    {
        Assert.Equal(expected, Ensure.ColorHex(input, "color"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("C94C73")]
    [InlineData("#C94C7")]
    [InlineData("#C94C733")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData(" #C94C73")]
    public void ColorHex_RejectsAnythingButSixHexDigitsWithAHash(string? input)
    {
        Assert.Throws<DomainException>(() => Ensure.ColorHex(input, "color"));
    }

    [Theory]
    [InlineData("outdoor")]
    [InlineData("first-birthday")]
    [InlineData("a1-b2-c3")]
    [InlineData("7")]
    public void Slugs_IsValid_AcceptsLowerCaseWordsJoinedBySingleHyphens(string slug)
    {
        Assert.True(Slugs.IsValid(slug));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Outdoor")]
    [InlineData("first birthday")]
    [InlineData("-outdoor")]
    [InlineData("outdoor-")]
    [InlineData("first--birthday")]
    [InlineData("outdoor!")]
    public void Slugs_IsValid_RejectsEverythingElse(string? slug)
    {
        Assert.False(Slugs.IsValid(slug));
    }

    [Fact]
    public void Slugs_IsValid_EnforcesTheMaximumLength()
    {
        Assert.True(Slugs.IsValid(new string('a', Slugs.MaxLength)));
        Assert.False(Slugs.IsValid(new string('a', Slugs.MaxLength + 1)));
    }
}
