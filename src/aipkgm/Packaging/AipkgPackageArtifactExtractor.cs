using System.IO.Compression;

namespace Aipkgm.Packaging;

public sealed class AipkgPackageArtifactExtractor
{
    /// <summary>
    /// Plans file extraction operations for a manifest artifact path.
    /// </summary>
    /// <param name="packagePath">Path to the package archive.</param>
    /// <param name="artifactPath">Artifact path from the manifest.</param>
    /// <param name="destinationPath">Target file or directory path in the repository.</param>
    /// <returns>Extraction operations to execute.</returns>
    public IReadOnlyList<AipkgArtifactExtractionItem> Plan(string packagePath, string artifactPath, string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            throw new ArgumentException("Package path is required.", nameof(packagePath));
        }

        if (string.IsNullOrWhiteSpace(artifactPath))
        {
            throw new ArgumentException("Artifact path is required.", nameof(artifactPath));
        }

        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            throw new ArgumentException("Destination path is required.", nameof(destinationPath));
        }

        if (!File.Exists(packagePath))
        {
            throw new FileNotFoundException("Package file not found.", packagePath);
        }

        using var archive = ZipFile.OpenRead(packagePath);

        var fileEntry = archive.GetEntry(artifactPath);
        if (fileEntry is not null)
        {
            return [new AipkgArtifactExtractionItem(fileEntry.FullName, destinationPath)];
        }

        var directoryPrefix = artifactPath.EndsWith("/", StringComparison.Ordinal)
            ? artifactPath
            : $"{artifactPath}/";

        var entries = archive.Entries
            .Where(static e => !string.IsNullOrEmpty(e.Name))
            .Where(e => e.FullName.StartsWith(directoryPrefix, StringComparison.Ordinal))
            .Select(e => new AipkgArtifactExtractionItem(
                e.FullName,
                Path.Combine(destinationPath, e.FullName[directoryPrefix.Length..].Replace('/', Path.DirectorySeparatorChar))))
            .ToList();

        if (entries.Count == 0)
        {
            throw new AipkgPackagingException($"Artifact path '{artifactPath}' is referenced by manifest but missing in archive.");
        }

        return entries;
    }

    /// <summary>
    /// Extracts planned package entries to target file paths.
    /// </summary>
    /// <param name="packagePath">Path to the package archive.</param>
    /// <param name="items">Planned extraction items.</param>
    public void Extract(string packagePath, IReadOnlyList<AipkgArtifactExtractionItem> items)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            throw new ArgumentException("Package path is required.", nameof(packagePath));
        }

        ArgumentNullException.ThrowIfNull(items);

        if (!File.Exists(packagePath))
        {
            throw new FileNotFoundException("Package file not found.", packagePath);
        }

        using var archive = ZipFile.OpenRead(packagePath);

        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item);

            var entry = archive.GetEntry(item.EntryPath)
                ?? throw new AipkgPackagingException($"Package entry '{item.EntryPath}' not found.");

            var directoryPath = Path.GetDirectoryName(item.DestinationPath);
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            using var source = entry.Open();
            using var destination = File.Create(item.DestinationPath);
            source.CopyTo(destination);
        }
    }
}
