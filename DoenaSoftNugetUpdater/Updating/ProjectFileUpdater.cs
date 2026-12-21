using System.Diagnostics;
using System.Xml.Linq;
using DoenaSoft.NugetUpdater.Infrastructure;
using DoenaSoft.NugetUpdater.Models;
using DoenaSoft.NugetUpdater.Writing;
using NuGet.Versioning;

namespace DoenaSoft.NugetUpdater.Updating;

/// <summary>
/// Applies resolved version updates to project files in memory and saves only
/// the files that actually changed, including HintPath patching for packages.config.
/// </summary>
internal sealed class ProjectFileUpdater
{
    private static readonly string[] ProjectExtensions = ["*.csproj", "*.vbproj"];

    private readonly string _rootPath;
    private readonly ILogger _logger;

    [DebuggerStepThrough]
    public ProjectFileUpdater(string rootPath, ILogger logger)
    {
        _rootPath = rootPath;
        _logger = logger;
    }

    public UpdateResult ApplyUpdates(
        List<FileEntry> fileEntries
        , Dictionary<string, NuGetVersion> latestVersions)
    {
        var updatedFiles = 0;
        var updatedRefs = 0;
        var alreadyCurrent = 0;
        var updates = new List<PackageUpdate>();
        var touchedFiles = new List<string>();

        foreach (var entry in fileEntries)
        {
            var r = this.ApplyFileUpdate(entry, latestVersions);
            updatedRefs += r.UpdatedRefs;
            updatedFiles += r.UpdatedFiles;
            alreadyCurrent += r.AlreadyCurrent;
            updates.AddRange(r.Updates);
            touchedFiles.AddRange(r.TouchedFiles);
        }

        return new UpdateResult(updatedRefs, updatedFiles, alreadyCurrent, updates, touchedFiles);
    }

    private UpdateResult ApplyFileUpdate(
        FileEntry entry
        , Dictionary<string, NuGetVersion> latestVersions)
    {
        var relPath = Path.GetRelativePath(_rootPath, entry.Path);
        var isPackagesConfig = Path.GetFileName(entry.Path).Equals("packages.config", StringComparison.OrdinalIgnoreCase);
        var hintPathUpdates = new List<HintPathUpdate>();
        var updates = new List<PackageUpdate>();
        var alreadyCurrent = 0;

        foreach (var r in entry.Refs)
        {
            if (!latestVersions.TryGetValue(r.PackageId, out var latest))
            {
                continue;
            }

            var currentStr = r.CurrentVersion;
            NuGetVersion.TryParse(currentStr, out var current);
            if (current != null && latest <= current)
            {
                alreadyCurrent++;
                continue;
            }

            r.SetVersion(latest.ToString());
            _logger.WriteLine($"  [{relPath}]  {r.PackageId}: {currentStr} -> {latest}");
            updates.Add(new PackageUpdate(r.PackageId, string.IsNullOrEmpty(currentStr) ? "(none)" : currentStr, latest.ToString()));

            if (isPackagesConfig && !string.IsNullOrEmpty(currentStr))
            {
                hintPathUpdates.Add(new HintPathUpdate(r.PackageId, currentStr, latest.ToString()));
            }
        }

        if (updates.Count == 0)
        {
            return new UpdateResult(0, 0, alreadyCurrent, [], []);
        }

        XmlDocumentWriter docWriter = isPackagesConfig
            ? new PackagesDocumentWriter(entry.Path)
            : new ProjectDocumentWriter(entry.Path);

        docWriter.Save(entry.Doc);

        var touchedFiles = new List<string>
        {
            relPath
        };

        if (isPackagesConfig && hintPathUpdates.Count > 0)
        {
            var configDir = Path.GetDirectoryName(entry.Path)!;
            touchedFiles.AddRange(this.PatchSiblingHintPaths(configDir, hintPathUpdates));
        }

        return new UpdateResult(updates.Count, touchedFiles.Count, alreadyCurrent, updates, touchedFiles);
    }

    private List<string> PatchSiblingHintPaths(string configDir, List<HintPathUpdate> hintPathUpdates)
    {
        var patchedFiles = new List<string>();
        var siblingPaths = ProjectExtensions
            .SelectMany(ext => Directory.EnumerateFiles(configDir, ext))
            .ToList();

        foreach (var siblingPath in siblingPaths)
        {
            if (this.TryPatchSiblingFile(siblingPath, hintPathUpdates))
            {
                patchedFiles.Add(Path.GetRelativePath(_rootPath, siblingPath));
            }
        }

        return patchedFiles;
    }

    private bool TryPatchSiblingFile(string siblingPath, List<HintPathUpdate> hintPathUpdates)
    {
        XDocument siblingDoc;
        try
        {
            var xml = File.ReadAllText(siblingPath);
            siblingDoc = XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
        }
        catch
        {
            return false;
        }

        var changed = false;
        foreach (var hintEl in siblingDoc.Descendants().Where(e => e.Name.LocalName == "HintPath"))
        {
            changed |= PatchHintPath(hintEl, hintPathUpdates);
        }

        if (!changed)
        {
            return false;
        }

        _logger.WriteLine($"  [{Path.GetRelativePath(_rootPath, siblingPath)}]  HintPath(s) updated");
        new ProjectDocumentWriter(siblingPath).Save(siblingDoc);

        return true;
    }

    private static bool PatchHintPath(XElement hintEl, List<HintPathUpdate> hintPathUpdates)
    {
        var changed = false;
        foreach (var update in hintPathUpdates)
        {
            var oldToken = $"{update.PackageId}.{update.OldVersion}";
            var newToken = $"{update.PackageId}.{update.NewVersion}";
            if (hintEl.Value.Contains(oldToken, StringComparison.OrdinalIgnoreCase))
            {
                hintEl.Value = hintEl.Value.Replace(oldToken, newToken, StringComparison.OrdinalIgnoreCase);
                changed = true;
            }
        }

        return changed;
    }
}
