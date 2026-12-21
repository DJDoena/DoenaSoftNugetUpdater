using DoenaSoft.NugetUpdater.Infrastructure;
using DoenaSoft.NugetUpdater.Models;
using DoenaSoft.NugetUpdater.Orchestration;

namespace DoenaSoft.NugetUpdater;

internal static class Program
{
    private const string PackagePrefix = "DoenaSoft";

    private const string DefaultFeedUrl = "https://api.nuget.org/v3/index.json";

    private static async Task<int> Main(string[] args)
    {
        Console.WriteLine($"v{typeof(Program).Assembly.GetName().Version}");

        var updateRoot = Path.GetFullPath(args.GetArgValue("--update") ?? Directory.GetCurrentDirectory());
        var feedUrl = args.GetArgValue("--feedurl") ?? DefaultFeedUrl;

        var logger = new RecordingLogger(new ConsoleLogger());

        try
        {
            using var reader = new NuGetFeedReader();

            var processor = new ProjectFileProcessor(reader, logger);

            var updates = await processor.ProcessAsync(feedUrl, updateRoot, PackagePrefix).ConfigureAwait(false);

            if (updates.Count > 0)
            {
                ReportUpdates(updates, logger);
            }

            return 0;
        }
        catch (Exception ex)
        {
            logger.WriteErrorLine($"ERROR: {ex.Message}");

            return 2;
        }
    }

    private static void ReportUpdates(IReadOnlyList<PackageUpdate> updates, RecordingLogger logger)
    {
        logger.WriteLine();
        logger.WriteLine("Version changes:");
        foreach (var u in updates.Distinct().OrderBy(u => u.PackageId, StringComparer.OrdinalIgnoreCase))
        {
            logger.WriteLine($"  {u.PackageId}: {u.FromVersion} -> {u.ToVersion}");
        }

        WriteLogFile(logger);

        if (!Console.IsInputRedirected)
        {
            logger.WriteLine();
            logger.WriteLine("Press <enter> to exit...");
            Console.ReadLine();
        }
    }

    private static void WriteLogFile(RecordingLogger logger)
    {
        var fileName = $"DoenaSoftNugetUpdater_{DateTime.Now:yyyyMMdd_HHmmss}.log";

        var logPath = Path.Combine(AppContext.BaseDirectory, "Logs", fileName);

        try
        {
            logger.SaveTo(logPath);

            logger.WriteLine();
            logger.WriteLine($"Log written to: {logPath}");
        }
        catch (Exception ex)
        {
            logger.WriteErrorLine($"WARN: Could not write log file '{logPath}': {ex.Message}");
        }
    }

    // Returns the value that follows <flag> in the args array, or null if not found.
    private static string GetArgValue(this string[] args
        , string flag)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }
}
