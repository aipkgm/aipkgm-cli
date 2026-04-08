using System.IO.Compression;
using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging.ManifestData;

namespace Aipkgm.Packaging;

public sealed class AipkgPackageWriter
{
    public const string ManifestEntryPath = "aipkg.json";

    public void Write(string sourceDirectory, PackageManifest manifest, string outputPackagePath)
    {
        if (string.IsNullOrWhiteSpace(sourceDirectory))
        {
            throw new ArgumentException("Source directory is required.", nameof(sourceDirectory));
        }

        if (string.IsNullOrWhiteSpace(outputPackagePath))
        {
            throw new ArgumentException("Output package path is required.", nameof(outputPackagePath));
        }

        ArgumentNullException.ThrowIfNull(manifest);

        if (!Directory.Exists(sourceDirectory))
        {
            throw new DirectoryNotFoundException($"Source directory not found: '{sourceDirectory}'.");
        }

        EnsureArtifactsExistOnDisk(sourceDirectory, manifest);
        ValidateArtifactContents(sourceDirectory, manifest);

        var manifestWithIntegrity = AddArtifactIntegrity(sourceDirectory, manifest);
        var validation = ManifestValidator.Validate(manifestWithIntegrity);
        if (!validation.IsValid)
        {
            throw new AipkgPackagingException($"Manifest validation failed: {string.Join(" | ", validation.Errors)}");
        }

        var outputDirectory = Path.GetDirectoryName(outputPackagePath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        if (File.Exists(outputPackagePath))
        {
            File.Delete(outputPackagePath);
        }

        using var archive = ZipFile.Open(outputPackagePath, ZipArchiveMode.Create);
        WriteManifestEntry(archive, manifestWithIntegrity);
        WriteArtifactsEntries(archive, sourceDirectory, manifestWithIntegrity);
    }

    private static PackageManifest AddArtifactIntegrity(string sourceDirectory, PackageManifest manifest)
    {
        var artifactsWithIntegrity = manifest.Artifacts
            .Select(artifact => artifact with { Integrity = ComputeArtifactIntegrity(sourceDirectory, artifact) })
            .ToList();

        return manifest with { Artifacts = artifactsWithIntegrity };
    }

    private static void WriteManifestEntry(ZipArchive archive, PackageManifest manifest)
    {
        var entry = archive.CreateEntry(ManifestEntryPath, CompressionLevel.Optimal);
        var data = ManifestJsonMapper.ToData(manifest);

        using var stream = entry.Open();
        JsonSerializer.Serialize(stream, data, ManifestJsonSerializerOptions.StrictWrite);
    }

    private static void WriteArtifactsEntries(ZipArchive archive, string sourceDirectory, PackageManifest manifest)
    {
        foreach (var artifact in manifest.Artifacts)
        {
            var sourcePath = Path.Combine(sourceDirectory, artifact.Path.Replace('/', Path.DirectorySeparatorChar));

            if (File.Exists(sourcePath))
            {
                archive.CreateEntryFromFile(sourcePath, artifact.Path, CompressionLevel.Optimal);
                continue;
            }

            if (!Directory.Exists(sourcePath))
            {
                throw new AipkgPackagingException($"Artifact source path not found: '{artifact.Path}'.");
            }

            var files = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var relativeInArtifact = Path.GetRelativePath(sourcePath, file)
                    .Replace('\\', '/');
                var entryName = $"{artifact.Path.TrimEnd('/')}/{relativeInArtifact}";
                archive.CreateEntryFromFile(file, entryName, CompressionLevel.Optimal);
            }
        }
    }

    private static void EnsureArtifactsExistOnDisk(string sourceDirectory, PackageManifest manifest)
    {
        foreach (var artifact in manifest.Artifacts)
        {
            var sourcePath = Path.Combine(sourceDirectory, artifact.Path.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sourcePath) && !Directory.Exists(sourcePath))
            {
                throw new AipkgPackagingException($"Artifact source path not found: '{artifact.Path}'.");
            }
        }
    }

    private static void ValidateArtifactContents(string sourceDirectory, PackageManifest manifest)
    {
        var errors = manifest.Artifacts
            .SelectMany(artifact => AgentSkillSpecificationValidator.ValidateDirectory(sourceDirectory, artifact))
            .ToList();

        if (errors.Count > 0)
        {
            throw new AipkgPackagingException($"Artifact validation failed: {string.Join(" | ", errors)}");
        }
    }

    private static string ComputeArtifactIntegrity(string sourceDirectory, ArtifactManifest artifact)
    {
        var sourcePath = Path.Combine(sourceDirectory, artifact.Path.Replace('/', Path.DirectorySeparatorChar));

        return ArtifactIntegrityCalculator.ComputeForPath(sourcePath);
    }
}
