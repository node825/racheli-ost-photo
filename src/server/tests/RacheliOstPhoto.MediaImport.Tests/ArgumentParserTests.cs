namespace RacheliOstPhoto.MediaImport.Tests;

public class ArgumentParserTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "rop-root"));

    [Fact]
    public void Parse_SourceOnly_AppliesDefaultsRelativeToTheRepositoryRoot()
    {
        var parsed = ArgumentParser.Parse(["--source", "originals"], Root);

        var arguments = Assert.IsType<ImportArguments>(parsed.Arguments);
        Assert.Equal(Path.Combine(Root, "originals"), arguments.SourceFolder);
        Assert.Equal(Path.Combine(Root, "seed", "media-import-map.json"), arguments.MapFile);
        Assert.Equal(Path.Combine(Root, "src", "server", "RacheliOstPhoto.Api", "media"), arguments.MediaRoot);
        Assert.Equal($"Data Source={Path.Combine(Root, "src", "server", "RacheliOstPhoto.Api", "app.db")}", arguments.ConnectionString);
        Assert.False(arguments.DryRun);
    }

    [Fact]
    public void Parse_BareFolder_IsTheSource()
    {
        var parsed = ArgumentParser.Parse(["originals", "--dry-run"], Root);

        Assert.Equal(Path.Combine(Root, "originals"), parsed.Arguments!.SourceFolder);
        Assert.True(parsed.Arguments.DryRun);
    }

    [Fact]
    public void Parse_EveryOption_InBothSpellings()
    {
        var absoluteSource = Path.Combine(Root, "elsewhere");
        var parsed = ArgumentParser.Parse(
            ["--source=" + absoluteSource, "--map", "custom.json", "--media-root=out/media", "--connection", "Data Source=:memory:", "--dry-run"],
            Root);

        var arguments = parsed.Arguments!;
        Assert.Equal(absoluteSource, arguments.SourceFolder);
        Assert.Equal(Path.Combine(Root, "custom.json"), arguments.MapFile);
        Assert.Equal(Path.Combine(Root, "out", "media"), arguments.MediaRoot);
        Assert.Equal("Data Source=:memory:", arguments.ConnectionString);
        Assert.True(arguments.DryRun);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void Parse_HelpSwitch_AsksForHelp(string flag)
    {
        var parsed = ArgumentParser.Parse(["--source", "x", flag], Root);

        Assert.True(parsed.ShowHelp);
        Assert.Null(parsed.Arguments);
    }

    [Fact]
    public void Parse_MissingSource_IsAnError()
    {
        var parsed = ArgumentParser.Parse(["--dry-run"], Root);

        Assert.Null(parsed.Arguments);
        Assert.Contains("--source", parsed.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--bogus", "value")]
    [InlineData("--source", "a", "b")]
    [InlineData("--map")]
    public void Parse_UnknownOrIncompleteOptions_AreErrors(params string[] args)
    {
        var parsed = ArgumentParser.Parse(args, Root);

        Assert.Null(parsed.Arguments);
        Assert.False(parsed.ShowHelp);
        Assert.NotNull(parsed.Error);
    }
}
