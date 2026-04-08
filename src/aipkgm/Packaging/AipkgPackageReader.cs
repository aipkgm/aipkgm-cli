using System.IO.Compression;
using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging.ManifestData;

namespace Aipkgm.Packaging;

public sealed class AipkgPackageReader
{
    public const string ManifestEntryPath = "aipkg.json";

    public AipkgPackageReadResult Read(string packagePath)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            throw new ArgumentException("Package path is required.", nameof(packagePath));
        }

        if (!File.Exists(packagePath))
        {
            throw new FileNotFoundException("Package file not found.", packagePath);
        }

        try
        {
            using var archive = ZipFile.OpenRead(packagePath);
            var manifestEntry = archive.GetEntry(ManifestEntryPath)
                ?? throw new AipkgPackagingException("Missing required entry 'aipkg.json'.");

            PackageManifestData data;
            using (var stream = manifestEntry.Open())
            {
                data = JsonSerializer.Deserialize<PackageManifestData>(stream, ManifestJsonSerializerOptions.StrictRead)
                    ?? throw new AipkgPackagingException("Manifest content is empty.");
            }

            var manifest = ManifestJsonMapper.ToDomain(data);
            var validation = ManifestValidator.Validate(manifest);
            if (!validation.IsValid)
            {
                throw new AipkgPackagingException($"Manifest validation failed: {string.Join(" | ", validation.Errors)}");
            }

            ValidateArtifactsExistInArchive(manifest, archive);
            ValidateArtifactContents(manifest, archive);

            return new AipkgPackageReadResult(packagePath, manifest);
        }
        catch (AipkgPackagingException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            throw new AipkgPackagingException("Invalid JSON manifest format.", ex);
        }
        catch (InvalidDataException ex)
        {
            throw new AipkgPackagingException("Invalid package archive format.", ex);
        }
    }

    private static void ValidateArtifactsExistInArchive(PackageManifest manifest, ZipArchive archive)
    {
        var entryNames = archive.Entries
            .Select(e => e.FullName)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var artifact in manifest.Artifacts)
        {
            var fileMatch = entryNames.Contains(artifact.Path);
            var directoryPrefix = artifact.Path.EndsWith('/')
                ? artifact.Path
                : $"{artifact.Path}/";
            var directoryMatch = entryNames.Any(name => name.StartsWith(directoryPrefix, StringComparison.Ordinal));

            if (!fileMatch && !directoryMatch)
            {
                throw new AipkgPackagingException($"Artifact path '{artifact.Path}' is referenced by manifest but missing in archive.");
            }
        }
    }

    private static void ValidateArtifactContents(PackageManifest manifest, ZipArchive archive)
    {
        var errors = manifest.Artifacts
            .SelectMany(artifact => AgentSkillSpecificationValidator.ValidateArchive(archive, artifact))
            .ToList();

        if (errors.Count > 0)
        {
            throw new AipkgPackagingException($"Artifact validation failed: {string.Join(" | ", errors)}");
        }
    }
}
