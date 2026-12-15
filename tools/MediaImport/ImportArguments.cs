namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// What the command line asked for, with every path already absolute. Relative paths given on the command line
/// and the defaults both resolve against the repository root, so the tool behaves the same from any directory.
/// </summary>
public sealed record ImportArguments(
    string SourceFolder,
    string MapFile,
    string MediaRoot,
    string ConnectionString,
    bool DryRun);

/// <summary>
/// The outcome of parsing: exactly one of <see cref="Arguments"/>, <see cref="ShowHelp"/> or <see cref="Error"/>
/// is set, so the entry point can map it straight onto an exit code.
/// </summary>
public sealed record ParsedCommandLine(ImportArguments? Arguments, bool ShowHelp, string? Error)
{
    public static ParsedCommandLine Help { get; } = new(null, true, null);

    public static ParsedCommandLine Ok(ImportArguments arguments) => new(arguments, false, null);

    public static ParsedCommandLine Fail(string error) => new(null, false, error);
}
