using System.Xml.Linq;

namespace DoenaSoft.NugetUpdater.Models;

internal sealed record FileEntry(string Path, XDocument Doc, List<PackageRef> Refs);
