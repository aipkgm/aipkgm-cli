using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class PackageIndexReader
{
    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public IReadOnlyList<IndexedPackage> ReadPackages(string repositoryPath, SourceConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        ArgumentNullException.ThrowIfNull(configuration);

        var packages = new List<IndexedPackage>();

        foreach (var source in configuration.Sources)
        {
            packages.AddRange(ReadPackagesFromSource(repositoryPath, source));
        }

        return packages;
    }

    /// <summary>
    /// Reads packages from a single source, resolving relative filesystem paths against <paramref name="basePath"/>.
    /// </summary>
    public IReadOnlyList<IndexedPackage> ReadPackagesFromSource(string basePath, PackageSource source)
    {
        if (string.IsNullOrWhiteSpace(basePath))
        {
            throw new ArgumentException("Base path is required.", nameof(basePath));
        }

        ArgumentNullException.ThrowIfNull(source);

        return string.Equals(source.Protocol, SourceProtocol.FileSystem, StringComparison.Ordinal)
            ? ReadFileSystemSource(basePath, source)
            : ReadHttpSource(source);
    }

    private static IReadOnlyList<IndexedPackage> ReadFileSystemSource(string repositoryPath, PackageSource source)
    {
        var indexPath = source.Index;
        var fullIndexPath = Path.IsPathFullyQualified(indexPath)
            ? Path.GetFullPath(indexPath)
            : Path.GetFullPath(Path.Combine(repositoryPath, indexPath));

        using var stream = File.OpenRead(fullIndexPath);
        return ReadIndex(stream, source.Protocol, source.Index);
    }

    private static IReadOnlyList<IndexedPackage> ReadHttpSource(PackageSource source)
    {
        if (!Uri.TryCreate(source.Index, UriKind.Absolute, out var uri)
            || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"HTTP source index must be an absolute HTTP(S) URL. Value: '{source.Index}'.");
        }

        using var httpClient = new HttpClient();
        using var stream = httpClient.GetStreamAsync(uri).GetAwaiter().GetResult();
        return ReadIndex(stream, source.Protocol, source.Index);
    }

    private static IReadOnlyList<IndexedPackage> ReadIndex(Stream stream, string protocol, string index)
    {
        var file = JsonSerializer.Deserialize<PackageIndexFile>(stream, _serializerOptions)
            ?? new PackageIndexFile(new Dictionary<string, IReadOnlyList<PackageIndexVersionEntry>>());

        var packages = new List<IndexedPackage>();
        foreach (var packageGroup in file.Packages)
        {
            if (string.IsNullOrWhiteSpace(packageGroup.Key))
            {
                throw new InvalidOperationException($"Invalid package index '{index}' ({protocol}): package id cannot be empty.");
            }

            var versions = packageGroup.Value ?? [];
            var seenVersions = new HashSet<string>(StringComparer.Ordinal);

            for (var i = 0; i < versions.Count; i++)
            {
                var versionEntry = versions[i];

                if (string.IsNullOrWhiteSpace(versionEntry.Version))
                {
                    throw new InvalidOperationException($"Invalid package index '{index}' ({protocol}): package '{packageGroup.Key}' has empty 'version' at index {i}.");
                }

                if (!seenVersions.Add(versionEntry.Version))
                {
                    throw new InvalidOperationException($"Invalid package index '{index}' ({protocol}): package '{packageGroup.Key}' contains duplicate version '{versionEntry.Version}'.");
                }

                packages.Add(new IndexedPackage(packageGroup.Key, versionEntry.Version, versionEntry.Path));
            }
        }

        return packages;
    }
}

internal sealed record IndexedPackage(string Id, string Version, string? Path);

internal sealed record PackageIndexFile([property: JsonPropertyName("packages")] IReadOnlyDictionary<string, IReadOnlyList<PackageIndexVersionEntry>> Packages);

internal sealed record PackageIndexVersionEntry(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("path")] string? Path = null);
