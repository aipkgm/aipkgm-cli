using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class ListCommandHandler
{
    private readonly SourceConfigurationStore _sourceStore;
    private readonly PackageIndexReader _indexReader;
    private readonly PackageIndexCache _cache;

    public ListCommandHandler()
        : this(new SourceConfigurationStore(), new PackageIndexReader(), new PackageIndexCache())
    {
    }

    public ListCommandHandler(SourceConfigurationStore sourceStore, PackageIndexReader indexReader, PackageIndexCache cache)
    {
        ArgumentNullException.ThrowIfNull(sourceStore);
        ArgumentNullException.ThrowIfNull(indexReader);
        ArgumentNullException.ThrowIfNull(cache);

        _sourceStore = sourceStore;
        _indexReader = indexReader;
        _cache = cache;
    }

    /// <summary>
    /// Lists available packages from all configured sources.
    /// </summary>
    public int Execute(ListOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.EnsureInitialized();
        var configuration = _sourceStore.Read();

        if (configuration.Sources.Count == 0)
        {
            Console.WriteLine("No source configured.");
            return 0;
        }

        if (options.Refresh)
        {
            _cache.InvalidateAll();
        }

        var basePath = Directory.GetCurrentDirectory();
        var listedPackages = new List<ListedPackage>();
        var errors = new List<string>();

        foreach (var source in configuration.Sources)
        {
            try
            {
                var packages = ReadOrCacheSource(basePath, source, options.Refresh);
                var sourceLabel = source.Index;

                foreach (var package in packages)
                {
                    listedPackages.Add(new ListedPackage(package.Id, package.Version, sourceLabel));
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or HttpRequestException)
            {
                errors.Add($"{source.Protocol} {source.Index}: {ex.Message}");
            }
        }

        listedPackages.Sort(static (left, right) =>
        {
            var idComparison = string.Compare(left.Id, right.Id, StringComparison.Ordinal);
            return idComparison != 0
                ? idComparison
                : string.Compare(left.Version, right.Version, StringComparison.Ordinal);
        });

        if (!string.IsNullOrWhiteSpace(options.Filter))
        {
            listedPackages = listedPackages
                .Where(p => p.Id.Contains(options.Filter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        WriteOutput(listedPackages, options.Format);
        WriteErrors(errors);

        return errors.Count > 0 && listedPackages.Count == 0 ? 1 : 0;
    }

    private IReadOnlyList<IndexedPackage> ReadOrCacheSource(string basePath, PackageSource source, bool forceRefresh)
    {
        if (!forceRefresh)
        {
            var cached = _cache.TryRead(source);
            if (cached is not null)
            {
                return cached.Packages
                    .Select(p => new IndexedPackage(p.Id, p.Version, p.Path))
                    .ToList();
            }
        }

        var packages = _indexReader.ReadPackagesFromSource(basePath, source);
        _cache.Write(source, packages);
        return packages;
    }

    private static void WriteOutput(IReadOnlyList<ListedPackage> packages, string format)
    {
        if (string.Equals(format, ListFormat.Json, StringComparison.Ordinal))
        {
            var output = packages.Select(p => new ListedPackageJson { Id = p.Id, Version = p.Version, Source = p.Source }).ToList();
            Console.WriteLine(JsonSerializer.Serialize(output, ListJsonSerializerOptions.Value));
            return;
        }

        if (packages.Count == 0)
        {
            Console.WriteLine("No packages found.");
            return;
        }

        foreach (var package in packages)
        {
            Console.WriteLine($"{package.Id} {package.Version} (source: {package.Source})");
        }
    }

    private static void WriteErrors(IReadOnlyList<string> errors)
    {
        foreach (var error in errors)
        {
            Console.Error.WriteLine($"  Warning: {error}");
        }
    }
}

internal sealed record ListedPackage(string Id, string Version, string Source);

internal sealed class ListedPackageJson
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("version")]
    public string Version { get; init; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; init; } = string.Empty;
}

internal static class ListJsonSerializerOptions
{
    public static readonly JsonSerializerOptions Value = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
