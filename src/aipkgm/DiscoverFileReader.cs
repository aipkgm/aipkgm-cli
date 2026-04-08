using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

/// <summary>
/// Reads an aipkgm.discover.json file and returns the classified artifacts,
/// excluding the "unknown" group.
/// </summary>
internal sealed class DiscoverFileReader
{
    private static readonly JsonSerializerOptions _deserializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Reads and parses a discover file from the specified path.
    /// </summary>
    /// <param name="discoverPath">Absolute path to the discover JSON file.</param>
    /// <returns>The parsed discover result containing source and classified artifacts.</returns>
    public DiscoverResult Read(string discoverPath)
    {
        if (string.IsNullOrWhiteSpace(discoverPath))
        {
            throw new ArgumentException("Discover file path is required.", nameof(discoverPath));
        }

        if (!File.Exists(discoverPath))
        {
            throw new FileNotFoundException($"Discover file not found: '{discoverPath}'.", discoverPath);
        }

        var json = File.ReadAllText(discoverPath);
        var indexFile = JsonSerializer.Deserialize<ArtifactIndexFile>(json, _deserializerOptions)
            ?? throw new InvalidOperationException("Discover file content is empty.");

        if (string.IsNullOrWhiteSpace(indexFile.Source))
        {
            throw new InvalidOperationException("Discover file is missing the 'source' field.");
        }

        if (!Directory.Exists(indexFile.Source))
        {
            throw new DirectoryNotFoundException($"Source directory from discover file not found: '{indexFile.Source}'.");
        }

        var classifiedArtifacts = new Dictionary<string, IReadOnlyList<ArtifactIndexEntry>>();
        foreach (var (kind, entries) in indexFile.Artifacts)
        {
            if (string.Equals(kind, "unknown", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            classifiedArtifacts[kind] = entries;
        }

        return new DiscoverResult(indexFile.Source, classifiedArtifacts);
    }
}

internal sealed record DiscoverResult(
    string Source,
    IReadOnlyDictionary<string, IReadOnlyList<ArtifactIndexEntry>> Artifacts);
