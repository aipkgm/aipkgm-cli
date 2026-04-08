using System.IO.Compression;
using System.Text.Json;
using Aipkgm.Packaging;
using Aipkgm.Packaging.ManifestData;

namespace Aipkgm;

internal sealed class InspectCommandHandler
{
    private readonly AipkgPackageReader _packageReader;

    public InspectCommandHandler()
        : this(new AipkgPackageReader())
    {
    }

    public InspectCommandHandler(AipkgPackageReader packageReader)
    {
        ArgumentNullException.ThrowIfNull(packageReader);
        _packageReader = packageReader;
    }

    public int Execute(InspectOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var packagePath = Path.GetFullPath(options.PackagePath);
        if (!File.Exists(packagePath))
        {
            throw new FileNotFoundException($"Package file not found: '{packagePath}'.", packagePath);
        }

        var showManifest = options.ShowManifest;
        var showContents = options.ShowContents;
        if (!showManifest && !showContents)
        {
            showManifest = true;
            showContents = true;
        }

        var format = options.Format;
        if (!string.Equals(format, InspectFormat.Text, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(format, InspectFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Inspect format must be 'text' or 'json'.", nameof(options));
        }

        if (string.Equals(format, InspectFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            WriteJson(packagePath, showManifest, showContents);
            return 0;
        }

        if (showManifest)
        {
            WriteManifest(packagePath);
        }

        if (showContents)
        {
            if (showManifest)
            {
                Console.WriteLine();
            }

            WriteContents(packagePath);
        }

        return 0;
    }

    private void WriteJson(string packagePath, bool showManifest, bool showContents)
    {
        var payload = new Dictionary<string, object?>(StringComparer.Ordinal);

        if (showManifest)
        {
            var result = _packageReader.Read(packagePath);
            payload["manifest"] = ManifestJsonMapper.ToData(result.Manifest);
        }

        if (showContents)
        {
            payload["contents"] = ReadContents(packagePath);
        }

        Console.WriteLine(JsonSerializer.Serialize(payload, ManifestJsonSerializerOptions.StrictWrite));
    }

    private void WriteManifest(string packagePath)
    {
        var result = _packageReader.Read(packagePath);
        var data = ManifestJsonMapper.ToData(result.Manifest);
        var json = JsonSerializer.Serialize(data, ManifestJsonSerializerOptions.StrictWrite);

        Console.WriteLine("Manifest:");
        Console.WriteLine(json);
    }

    private static void WriteContents(string packagePath)
    {
        Console.WriteLine("Contents:");
        foreach (var entry in ReadContents(packagePath))
        {
            Console.WriteLine(entry);
        }
    }

    private static IReadOnlyList<string> ReadContents(string packagePath)
    {
        using var archive = ZipFile.OpenRead(packagePath);
        return archive.Entries
            .Select(static entry => entry.FullName)
            .OrderBy(static entry => entry, StringComparer.Ordinal)
            .ToList();
    }
}
