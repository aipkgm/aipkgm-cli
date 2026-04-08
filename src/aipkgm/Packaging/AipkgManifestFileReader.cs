using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging.ManifestData;

namespace Aipkgm.Packaging;

public sealed class AipkgManifestFileReader
{
    public PackageManifest Read(string manifestPath)
    {
        if (string.IsNullOrWhiteSpace(manifestPath))
        {
            throw new ArgumentException("Manifest path is required.", nameof(manifestPath));
        }

        if (!File.Exists(manifestPath))
        {
            throw new FileNotFoundException("Manifest file not found.", manifestPath);
        }

        try
        {
            using var stream = File.OpenRead(manifestPath);
            var data = JsonSerializer.Deserialize<PackageManifestData>(stream, ManifestJsonSerializerOptions.StrictRead)
                ?? throw new AipkgPackagingException("Manifest content is empty.");

            var manifest = ManifestJsonMapper.ToDomain(data);
            var validation = ManifestValidator.Validate(manifest);
            if (!validation.IsValid)
            {
                throw new AipkgPackagingException($"Manifest validation failed: {string.Join(" | ", validation.Errors)}");
            }

            return manifest;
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
            throw new AipkgPackagingException("Invalid manifest content.", ex);
        }
    }
}
