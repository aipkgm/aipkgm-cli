using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class PackageIndexCache
{
    private const string CacheDirectoryName = "cache";

    private static readonly TimeSpan _defaultTtl = TimeSpan.FromHours(1);

    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly string _cacheDirectoryPath;

    /// <summary>
    /// Creates a cache store inside a <c>cache/</c> subdirectory next to the running executable.
    /// </summary>
    public PackageIndexCache()
        : this(AppContext.BaseDirectory)
    {
    }

    /// <summary>
    /// Creates a cache store inside a <c>cache/</c> subdirectory of the specified directory.
    /// </summary>
    public PackageIndexCache(string configDirectoryPath)
    {
        if (string.IsNullOrWhiteSpace(configDirectoryPath))
        {
            throw new ArgumentException("Config directory path is required.", nameof(configDirectoryPath));
        }

        _cacheDirectoryPath = Path.Combine(Path.GetFullPath(configDirectoryPath), CacheDirectoryName);
    }

    /// <summary>
    /// Attempts to read a cached index for the given source. Returns <c>null</c> if the cache is missing or expired.
    /// </summary>
    public CachedPackageIndex? TryRead(PackageSource source, TimeSpan? ttl = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var filePath = GetCacheFilePath(source);
        if (!File.Exists(filePath))
        {
            return null;
        }

        CachedPackageIndex? cached;
        try
        {
            using var stream = File.OpenRead(filePath);
            cached = JsonSerializer.Deserialize<CachedPackageIndex>(stream, _serializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        if (cached is null)
        {
            return null;
        }

        var effectiveTtl = ttl ?? _defaultTtl;
        if (DateTime.UtcNow - cached.FetchedAtUtc > effectiveTtl)
        {
            return null;
        }

        return cached;
    }

    /// <summary>
    /// Writes packages to the cache for the given source.
    /// </summary>
    public void Write(PackageSource source, IReadOnlyList<IndexedPackage> packages)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(packages);

        Directory.CreateDirectory(_cacheDirectoryPath);

        var cached = new CachedPackageIndex(
            DateTime.UtcNow,
            source.Protocol,
            source.Index,
            packages.Select(p => new CachedPackageEntry(p.Id, p.Version, p.Path)).ToList());

        var filePath = GetCacheFilePath(source);
        using var stream = File.Create(filePath);
        JsonSerializer.Serialize(stream, cached, _serializerOptions);
    }

    /// <summary>
    /// Removes all cached index files.
    /// </summary>
    public void InvalidateAll()
    {
        if (Directory.Exists(_cacheDirectoryPath))
        {
            foreach (var file in Directory.EnumerateFiles(_cacheDirectoryPath, "*.json"))
            {
                File.Delete(file);
            }
        }
    }

    private string GetCacheFilePath(PackageSource source)
    {
        var key = $"{source.Protocol}:{source.Index}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16].ToLowerInvariant();
        return Path.Combine(_cacheDirectoryPath, $"{hash}.json");
    }
}

internal sealed record CachedPackageIndex(
    [property: JsonPropertyName("fetchedAtUtc")] DateTime FetchedAtUtc,
    [property: JsonPropertyName("protocol")] string Protocol,
    [property: JsonPropertyName("index")] string Index,
    [property: JsonPropertyName("packages")] IReadOnlyList<CachedPackageEntry> Packages);

internal sealed record CachedPackageEntry(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("path")] string? Path = null);
