using System.Text.Json.Serialization;

namespace DoenaSoft.NugetUpdater.Models;

internal sealed class VersionList
{
    [JsonPropertyName("versions")]
    public List<string> Versions { get; set; } = [];
}
