using System.Diagnostics;
using System.Xml.Linq;
using DoenaSoft.NugetUpdater.Infrastructure;
using DoenaSoft.NugetUpdater.Models;

namespace DoenaSoft.NugetUpdater.Scanning;

/// <summary>
/// Discovers project files under a root path and parses them to collect
/// <see cref="PackageRef"/> entries that match a given package ID prefix.
/// </summary>
internal sealed class ProjectFileScanner
{
    private static readonly string[] ProjectExtensions = ["*.csproj", "*.vbproj"];

    private readonly string _rootPath;
    private readonly string _packagePrefix;
    private readonly string _dotPrefix;
    private readonly ILogger _logger;

    [DebuggerStepThrough]
    public ProjectFileScanner(string rootPath, string packagePrefix, ILogger logger)
    {
        _rootPath = rootPath;
        _packagePrefix = packagePrefix;
        _dotPrefix = packagePrefix.TrimEnd('.') + ".";
        _logger = logger;
    }

    public List<string> EnumerateProjectFiles()
    {
        var result = ProjectExtensions
            .SelectMany(ext => Directory.EnumerateFiles(_rootPath, ext, SearchOption.AllDirectories))
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return result;
    }

    public ScanResult ScanAllFiles(List<string> projectFiles)
    {
        var packageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fileEntries = new List<FileEntry>();

        this.ScanSdkStyleFiles(projectFiles, fileEntries, packageIds);
        this.ScanPackagesConfigs(projectFiles, fileEntries, packageIds);

        return new ScanResult(fileEntries, packageIds);
    }

    private void ScanSdkStyleFiles(
        List<string> projectFiles
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        foreach (var file in projectFiles)
        {
            this.TryScanSdkStyleFile(file, fileEntries, packageIds);
        }
    }

    private void TryScanSdkStyleFile(
        string file
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        XDocument doc;
        try
        {
            var xml = File.ReadAllText(file);
            doc = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
        }
        catch (Exception ex)
        {
            _logger.WriteErrorLine($"  SKIP (parse error): {Path.GetRelativePath(_rootPath, file)}  [{ex.Message}]");
            return;
        }

        var refs = doc.Descendants()
            .Where(e => e.Name.LocalName == "PackageReference" && this.IsMatch(e.Attribute("Include")?.Value))
            .Select(e => new PackageRef(e))
            .ToList();

        this.AddEntry(file, doc, refs, fileEntries, packageIds);
    }

    private void ScanPackagesConfigs(
        List<string> projectFiles
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        var processedConfigs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in projectFiles)
        {
            var configPath = Path.Combine(Path.GetDirectoryName(file)!, "packages.config");
            if (!processedConfigs.Add(configPath) || !File.Exists(configPath))
            {
                continue;
            }

            this.TryScanPackagesConfigFile(configPath, fileEntries, packageIds);
        }
    }

    private void TryScanPackagesConfigFile(
        string configPath
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        XDocument configDoc;
        try
        {
            var xml = File.ReadAllText(configPath);
            configDoc = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
        }
        catch (Exception ex)
        {
            _logger.WriteErrorLine($"  SKIP (parse error): {Path.GetRelativePath(_rootPath, configPath)}  [{ex.Message}]");
            return;
        }

        var configRefs = configDoc.Descendants("package")
            .Where(e => this.IsMatch(e.Attribute("id")?.Value))
            .Select(e => new PackageRef(e))
            .ToList();

        this.AddEntry(configPath, configDoc, configRefs, fileEntries, packageIds);
    }

    private void AddEntry(
        string path
        , XDocument doc
        , List<PackageRef> refs
        , List<FileEntry> fileEntries
        , HashSet<string> packageIds)
    {
        if (refs.Count == 0)
        {
            return;
        }

        fileEntries.Add(new FileEntry(path, doc, refs));
        foreach (var r in refs)
        {
            packageIds.Add(r.PackageId);
        }
    }

    private bool IsMatch(string packageId)
        => !string.IsNullOrEmpty(packageId)
        && (packageId.Equals(_packagePrefix, StringComparison.OrdinalIgnoreCase)
            || packageId.StartsWith(_dotPrefix, StringComparison.OrdinalIgnoreCase));
}
