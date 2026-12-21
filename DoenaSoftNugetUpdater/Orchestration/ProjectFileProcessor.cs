using System.Diagnostics;
using DoenaSoft.NugetUpdater.Infrastructure;
using DoenaSoft.NugetUpdater.Models;
using DoenaSoft.NugetUpdater.Scanning;
using DoenaSoft.NugetUpdater.Updating;
using NuGet.Versioning;

namespace DoenaSoft.NugetUpdater.Orchestration;

internal sealed class ProjectFileProcessor
{
    private readonly NuGetFeedReader _reader;
    private readonly ILogger _logger;

    [DebuggerStepThrough]
    public ProjectFileProcessor(NuGetFeedReader reader, ILogger logger)
    {
        _reader = reader;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PackageUpdate>> ProcessAsync(
        string feedUrl
        , string rootPath
        , string packagePrefix
        , CancellationToken ct = default)
    {
        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"Root path not found: {rootPath}");
        }

        _logger.WriteLine($"Root:   {rootPath}");
        _logger.WriteLine($"Prefix: {packagePrefix}.*");
        _logger.WriteLine();

        var scanner = new ProjectFileScanner(rootPath, packagePrefix, _logger);
        var projectFiles = scanner.EnumerateProjectFiles();

        _logger.WriteLine($"Found {projectFiles.Count} project file(s). Scanning for matching PackageReference entries...");
        _logger.WriteLine();

        var scan = scanner.ScanAllFiles(projectFiles);

        if (scan.PackageIds.Count == 0)
        {
            _logger.WriteLine($"No PackageReference entries matching '{packagePrefix}.*' found. Nothing to do.");

            return [];
        }

        this.PrintMatchedPackages(rootPath, scan.FileEntries, scan.PackageIds);

        var latestVersions = await this.FetchLatestVersionsAsync(feedUrl, scan.PackageIds, ct).ConfigureAwait(false);

        var updater = new ProjectFileUpdater(rootPath, _logger);

        var result = updater.ApplyUpdates(scan.FileEntries, latestVersions);

        _logger.WriteLine();
        _logger.WriteLine($"Done.  {result.UpdatedRefs} reference(s) updated in {result.UpdatedFiles} file(s).  {result.AlreadyCurrent} already up-to-date.");

        this.PrintTouchedFiles(result.TouchedFiles);

        var updates = result.Updates;

        return updates;
    }

    private void PrintTouchedFiles(IReadOnlyList<string> touchedFiles)
    {
        if (touchedFiles.Count == 0)
        {
            return;
        }

        _logger.WriteLine();
        _logger.WriteLine("Touched paths (relative to root):");
        foreach (var path in touchedFiles.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            _logger.WriteLine($"  {path}");
        }
    }

    private void PrintMatchedPackages(
        string rootPath
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        _logger.WriteLine($"Matched {packageIds.Count} unique package(s) across {fileEntries.Count} file(s):");
        foreach (var entry in fileEntries)
        {
            _logger.WriteLine($"  {Path.GetRelativePath(rootPath, entry.Path)}");
            foreach (var r in entry.Refs)
            {
                _logger.WriteLine($"    {r.PackageId}  [{(string.IsNullOrEmpty(r.CurrentVersion) ? "no version" : r.CurrentVersion)}]");
            }
        }
        _logger.WriteLine();
    }

    private async Task<Dictionary<string, NuGetVersion>> FetchLatestVersionsAsync(
        string feedUrl
        , HashSet<string> packageIds
        , CancellationToken ct)
    {
        _logger.WriteLine("Fetching latest versions from feed...");
        var latestVersions = new Dictionary<string, NuGetVersion>(StringComparer.OrdinalIgnoreCase);
        foreach (var pkgId in packageIds.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var info = await _reader.GetPackageVersionsAsync(feedUrl, pkgId, ct).ConfigureAwait(false);
                latestVersions[pkgId] = info.LatestVersion;
                _logger.WriteLine($"  {pkgId,-60} {info.LatestVersion}");
            }
            catch (Exception ex)
            {
                _logger.WriteErrorLine($"  WARN: Could not resolve '{pkgId}': {ex.Message}");
            }
        }
        _logger.WriteLine();

        return latestVersions;
    }
}
