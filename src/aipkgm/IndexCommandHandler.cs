using System.Text.Json;
using System.Text.Json.Serialization;
using Aipkgm.Packaging;

namespace Aipkgm;

internal sealed class IndexCommandHandler
{
    private const string DefaultOutputFileName = "aipkgm.index.json";

    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public int Execute(IndexOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.SourceDirectory))
        {
            throw new ArgumentException("Source directory is required.", nameof(options));
        }

        var sourceDirectory = Path.GetFullPath(options.SourceDirectory);
        if (!Directory.Exists(sourceDirectory))
        {
            throw new DirectoryNotFoundException($"Source directory not found: '{sourceDirectory}'.");
        }

        var outputPath = options.WriteToStdout
            ? null
            : ResolveOutputPath(sourceDirectory, options.OutputPath);

        var reader = new AipkgPackageReader();
        var packages = new List<IndexedPackage>();
        var errors = new List<string>();

        var packageBasePath = outputPath is null
            ? sourceDirectory
            : Path.GetDirectoryName(outputPath) ?? sourceDirectory;

        foreach (var filePath in Directory.EnumerateFiles(sourceDirectory, "*.aipkg", SearchOption.AllDirectories))
        {
            try
            {
                var result = reader.Read(filePath);
                var packagePath = Path.GetRelativePath(packageBasePath, filePath).Replace('\\', '/');
                packages.Add(new IndexedPackage(result.Manifest.Id, result.Manifest.Version, packagePath));
            }
            catch (AipkgPackagingException ex)
            {
                var relativePath = Path.GetRelativePath(sourceDirectory, filePath).Replace('\\', '/');
                errors.Add($"{relativePath}: {ex.Message}");
            }
        }

        var groupedPackages = new SortedDictionary<string, IReadOnlyList<PackageIndexVersionEntry>>(StringComparer.Ordinal);

        foreach (var packageGroup in packages.GroupBy(static package => package.Id, StringComparer.Ordinal))
        {
            var versions = packageGroup
                .OrderByDescending(static package => package.Version, Comparer<string>.Create(PackageVersionComparer.Compare))
                .ThenBy(static package => package.Path, StringComparer.Ordinal)
                .Select(static package => new PackageIndexVersionEntry(package.Version, package.Path))
                .ToList();

            groupedPackages.Add(packageGroup.Key, versions);
        }

        var indexFile = new PackageIndexFile(groupedPackages);
        var json = JsonSerializer.Serialize(indexFile, _serializerOptions);

        if (outputPath is null)
        {
            Console.Out.WriteLine(json);
        }
        else
        {
            var outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            File.WriteAllText(outputPath, json);
            Console.WriteLine($"Indexed {packages.Count} package(s). Output: {outputPath}");
        }

        foreach (var errorMessage in errors)
        {
            Console.Error.WriteLine($"  Warning: {errorMessage}");
        }

        if (errors.Count > 0)
        {
            Console.Error.WriteLine($"{errors.Count} package(s) could not be read.");
            return 1;
        }

        return 0;
    }

    private static string ResolveOutputPath(string sourceDirectory, string? outputPath)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            return Path.Combine(sourceDirectory, DefaultOutputFileName);
        }

        return Path.IsPathFullyQualified(outputPath)
            ? Path.GetFullPath(outputPath)
            : Path.GetFullPath(Path.Combine(sourceDirectory, outputPath));
    }
}
