using System.Text.Json.Serialization;

namespace DoenaSoft.NugetUpdater.Models;

internal sealed class ServiceIndex
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("resources")]
    public List<ServiceResource> Resources { get; set; } = [];

    public string GetResourceUrl(string type)
        => this.Resources.FirstOrDefault(r => r.Type == type)?.Id;
}

internal sealed class ServiceResource
{
    [JsonPropertyName("@id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("@type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("comment")]
    public string Comment { get; set; } = string.Empty;
}
