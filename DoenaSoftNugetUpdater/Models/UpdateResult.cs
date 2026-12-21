namespace DoenaSoft.NugetUpdater.Models;

internal sealed record UpdateResult(
    int UpdatedRefs
    , int UpdatedFiles
    , int AlreadyCurrent
    , IReadOnlyList<PackageUpdate> Updates
    , IReadOnlyList<string> TouchedFiles);
