namespace DoenaSoft.NugetUpdater.Models;

internal sealed record PackageUpdate(string PackageId, string FromVersion, string ToVersion);
