using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Infrastructure.Persistence;
using RacheliOstPhoto.MediaImport;

// Exit codes: 0 success, 1 usage or fatal error, 2 the import finished but some files were skipped.
const int Success = 0;
const int UsageError = 1;
const int CompletedWithSkips = 2;

var currentDirectory = Directory.GetCurrentDirectory();
var repositoryRoot = RepositoryRoot.Locate(currentDirectory);

if (repositoryRoot is null)
{
    Console.Error.WriteLine($"Warning: no repository root (package.json plus seed/) found above {currentDirectory}; relative paths resolve from the current directory.");
}

var parsed = ArgumentParser.Parse(args, repositoryRoot ?? currentDirectory);

if (parsed.ShowHelp)
{
    Console.WriteLine(ArgumentParser.Usage);
    return Success;
}

if (parsed.Arguments is null)
{
    Console.Error.WriteLine(parsed.Error);
    Console.Error.WriteLine("Run with --help for usage.");
    return UsageError;
}

var arguments = parsed.Arguments;

if (!Directory.Exists(arguments.SourceFolder))
{
    Console.Error.WriteLine($"Source folder not found: {arguments.SourceFolder}");
    return UsageError;
}

if (!File.Exists(arguments.MapFile))
{
    Console.Error.WriteLine($"Mapping file not found: {arguments.MapFile}");
    return UsageError;
}

PrefixMap prefixMap;

try
{
    prefixMap = PrefixMap.Load(arguments.MapFile);
}
catch (InvalidDataException exception)
{
    Console.Error.WriteLine(exception.Message);
    return UsageError;
}

var plan = ImportPlan.Build(arguments.SourceFolder, prefixMap);

if (arguments.DryRun)
{
    // The plan is decided from the file names and leading bytes alone, so a dry run needs neither database nor media folder.
    PlanPrinter.Print(plan, Console.Out);
    return plan.Skipped.Count > 0 ? CompletedWithSkips : Success;
}

// Ctrl+C cancels the current file and lets the run end cleanly instead of killing the process mid-write.
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

try
{
    using var host = ImportHost.Create(arguments);
    await host.StartAsync(cancellation.Token);

    // A fresh database gets its schema here; the categories themselves come from the API's seed on first run.
    await host.Services.InitializeDatabaseAsync(applyMigrations: true, cancellation.Token);

    await using var scope = host.Services.CreateAsyncScope();
    var categories = await scope.ServiceProvider.GetRequiredService<ICategoryRepository>().GetAllAsync(cancellation.Token);

    if (categories.Count == 0)
    {
        Console.Error.WriteLine("The database has no categories, so there is nothing to import into.");
        Console.Error.WriteLine("Run `npm run dev` once so the API seeds them, then run the import again.");
        await host.StopAsync(CancellationToken.None);
        return UsageError;
    }

    var report = await scope.ServiceProvider.GetRequiredService<ImportService>().RunAsync(plan, cancellation.Token);

    ReportPrinter.Print(report, Console.Out);

    await host.StopAsync(CancellationToken.None);
    return report.Skipped.Count > 0 ? CompletedWithSkips : Success;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.Error.WriteLine("Import cancelled.");
    return UsageError;
}
