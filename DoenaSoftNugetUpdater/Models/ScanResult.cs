namespace DoenaSoft.NugetUpdater.Models;

internal sealed record ScanResult(List<FileEntry> FileEntries, HashSet<string> PackageIds);
