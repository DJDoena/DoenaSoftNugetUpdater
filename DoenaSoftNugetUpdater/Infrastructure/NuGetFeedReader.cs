using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using DoenaSoft.NugetUpdater.Models;
using NuGet.Versioning;

namespace DoenaSoft.NugetUpdater.Infrastructure;

internal sealed class NuGetFeedReader : IDisposable
{
    private static readonly JsonSerializerOptions _jsonOptions;

    private readonly HttpClient _httpClient;

    static NuGetFeedReader()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new LenientInt32Converter() }
        };
    }

    [DebuggerStepThrough]
    public NuGetFeedReader()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("DoenaSoftNugetUpdater/1.0");
    }

    /// <summary>
    /// Returns all available versions of a specific package from the flat container endpoint.
    /// </summary>
    public async Task<NuGetPackageInfo> GetPackageVersionsAsync(
        string feedUrl
        , string packageId
        , CancellationToken cancellationToken = default)
    {
        var serviceIndex = await this.FetchServiceIndexAsync(feedUrl, cancellationToken).ConfigureAwait(false);

        var packageBaseUrl = serviceIndex.GetResourceUrl("PackageBaseAddress/3.0.0")
            ?? throw new InvalidOperationException("Feed does not expose a PackageBaseAddress/3.0.0 endpoint.");

        var packageInfo = await this.FetchFromFlatContainerAsync(packageBaseUrl, packageId.Trim(), cancellationToken).ConfigureAwait(false);

        return packageInfo;
    }

    public void Dispose()
        => _httpClient.Dispose();

    private async Task<ServiceIndex> FetchServiceIndexAsync(string feedUrl, CancellationToken ct)
    {
        var url = feedUrl.TrimEnd('/');
        if (!url.EndsWith("index.json", StringComparison.OrdinalIgnoreCase))
        {
            url += "/index.json";
        }

        var result = await _httpClient.GetFromJsonAsync<ServiceIndex>(url, _jsonOptions, ct).ConfigureAwait(false);

        return result ?? throw new InvalidOperationException($"Empty or unparseable service index at '{url}'.");
    }

    private async Task<NuGetPackageInfo> FetchFromFlatContainerAsync(
        string packageBaseUrl
        , string packageId
        , CancellationToken ct)
    {
        var url = $"{packageBaseUrl.TrimEnd('/')}/{packageId.ToLowerInvariant()}/index.json";

        var result = await _httpClient.GetFromJsonAsync<VersionList>(url, _jsonOptions, ct).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Empty version list response for '{packageId}'.");

        var sortedVersions = result.Versions
            .Select(v =>
            {
                NuGetVersion.TryParse(v, out var nv);
                return nv;
            })
            .Where(v => v != null)
            .OrderBy(v => v)
            .ToList();

        var info = new NuGetPackageInfo(
            Id: packageId,
            LatestVersion: sortedVersions.LastOrDefault(),
            Versions: sortedVersions);

        return info;
    }
}
