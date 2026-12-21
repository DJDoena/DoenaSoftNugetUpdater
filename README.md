# DoenaSoft.NugetUpdater

A stand-alone .NET 10 CLI tool that scans a directory tree and updates every `DoenaSoft` NuGet package reference to the latest version available on nuget.org.

## Overview

The tool finds every `.csproj`, `.vbproj` and sibling `packages.config` file below the update root and updates each `PackageReference` / `<package>` entry whose ID equals `DoenaSoft` or starts with `DoenaSoft.`. Other packages are never touched. Versions are resolved via the feed's `PackageBaseAddress/3.0.0` endpoint. Files are saved in place (tab indentation, CRLF, UTF-8 without BOM) and only if something changed. For `packages.config`, matching `<HintPath>` elements in sibling project files are patched as well.

The tool has no project references and no packages beyond `NuGet.Versioning`.

## Build

```powershell
dotnet build DoenaSoftNugetUpdater\DoenaSoftNugetUpdater.csproj -c Release
```

## Usage

```
DoenaSoft.NugetUpdater.exe [--update <path>] [--feedurl <url>]
```

| Flag | Default | Description |
|---|---|---|
| `--update <path>` | Current directory | Root directory that is scanned recursively |
| `--feedurl <url>` | `https://api.nuget.org/v3/index.json` | NuGet v3 service index URL |

Flags are case-insensitive; flag and value are separate tokens.

## Output and log file

The tool prints progress to stdout and warnings/errors to stderr. It also lists the paths (relative to the update root) of every file it saved. When at least one package was updated, the complete output is also written to `Logs\DoenaSoftNugetUpdater_<yyyyMMdd_HHmmss>.log` next to the executable, and the log path is printed at the end.

## Notes

- Pre-releases are included when determining the latest version.
- No `dotnet restore` is run after updating.
- Only the `Version` attribute is updated; `Directory.Packages.props` (central package management) is not handled.
- Exit codes: `0` success, `2` unhandled error.
