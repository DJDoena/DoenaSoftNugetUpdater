using NuGet.Versioning;

namespace DoenaSoft.NugetUpdater.Models;

internal sealed record NuGetPackageInfo(
    string Id,
    NuGetVersion LatestVersion,
    IReadOnlyList<NuGetVersion> Versions);
