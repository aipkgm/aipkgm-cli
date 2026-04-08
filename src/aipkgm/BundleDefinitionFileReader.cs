using System.Text.Json;
using System.Text.Json.Serialization;
using Aipkgm.Manifest;

namespace Aipkgm;

internal sealed class BundleDefinitionFileReader
{
    private const string SupportedSchemaVersion = "1.0";

    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public BundleDefinition Read(string bundlePath)
    {
        if (string.IsNullOrWhiteSpace(bundlePath))
        {
            throw new ArgumentException("Bundle definition path is required.", nameof(bundlePath));
        }

        if (!File.Exists(bundlePath))
        {
            throw new FileNotFoundException($"Bundle definition file not found: '{bundlePath}'.", bundlePath);
        }

        BundleDefinitionData data;
        try
        {
            using var stream = File.OpenRead(bundlePath);
            data = JsonSerializer.Deserialize<BundleDefinitionData>(stream, _serializerOptions)
                ?? throw new InvalidOperationException("Bundle definition content is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Invalid JSON bundle definition format.", ex);
        }

        var definition = new BundleDefinition(
            data.SchemaVersion ?? string.Empty,
            data.Output,
            data.Discover is null
                ? new DiscoverResult(string.Empty, new Dictionary<string, IReadOnlyList<ArtifactIndexEntry>>())
                : new DiscoverResult(
                    data.Discover.Source ?? string.Empty,
                    data.Discover.Artifacts ?? new Dictionary<string, IReadOnlyList<ArtifactIndexEntry>>()),
            data.Artifacts?.Select(ToDomainArtifact).ToList() ?? [],
            data.Manifest is null
                ? new BundleManifestMetadata(string.Empty, string.Empty, string.Empty, null, null, [], null, null, null, null, null, [], [])
                : new BundleManifestMetadata(
                    data.Manifest.Id ?? string.Empty,
                    data.Manifest.Version ?? string.Empty,
                    data.Manifest.Name ?? string.Empty,
                    data.Manifest.Description,
                    data.Manifest.Publisher,
                    data.Manifest.Authors?.Where(static value => value is not null).Select(static value => value!).ToList() ?? [],
                    data.Manifest.License,
                    data.Manifest.Homepage,
                    data.Manifest.Repository,
                    data.Manifest.Documentation,
                    data.Manifest.MinClientVersion,
                    data.Manifest.Tags?.Where(static value => value is not null).Select(static value => value!).ToList() ?? [],
                    data.Manifest.Dependencies?.Select(static dependency => new PackageDependencyManifest(
                        dependency.Id ?? string.Empty,
                        dependency.VersionRange ?? string.Empty)).ToList() ?? []));

        Validate(definition);
        return definition;
    }

    private static void Validate(BundleDefinition definition)
    {
        if (!string.Equals(definition.SchemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("bundle.schemaVersion must be '1.0'.");
        }

        if (string.IsNullOrWhiteSpace(definition.Discover.Source))
        {
            throw new InvalidOperationException("bundle.discover.source is required.");
        }

        if (definition.Discover.Artifacts is null)
        {
            throw new InvalidOperationException("bundle.discover.artifacts is required.");
        }

        if (definition.Artifacts is null || definition.Artifacts.Count == 0)
        {
            throw new InvalidOperationException("bundle.artifacts must contain at least one entry.");
        }

        if (string.IsNullOrWhiteSpace(definition.Manifest.Id))
        {
            throw new InvalidOperationException("bundle.manifest.id is required.");
        }

        if (string.IsNullOrWhiteSpace(definition.Manifest.Version))
        {
            throw new InvalidOperationException("bundle.manifest.version is required.");
        }

        if (string.IsNullOrWhiteSpace(definition.Manifest.Name))
        {
            throw new InvalidOperationException("bundle.manifest.name is required.");
        }

        ValidateArtifacts(definition.Artifacts);
    }

    private static void ValidateArtifacts(IReadOnlyList<BundleArtifactDefinition> artifacts)
    {
        var seenArtifactIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var artifact in artifacts)
        {
            if (string.IsNullOrWhiteSpace(artifact.Id))
            {
                throw new InvalidOperationException("bundle.artifacts[].id is required.");
            }

            if (!seenArtifactIds.Add(artifact.Id))
            {
                throw new InvalidOperationException($"bundle.artifacts[].id '{artifact.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(artifact.Path))
            {
                throw new InvalidOperationException($"bundle.artifacts[].path is required for '{artifact.Id}'.");
            }

            if (!IsPortableRelativePath(artifact.Path))
            {
                throw new InvalidOperationException($"bundle.artifacts[].path '{artifact.Path}' is invalid.");
            }

            if (artifact.Kind != ArtifactKind.Instruction && artifact.InstructionScope is not null)
            {
                throw new InvalidOperationException($"bundle.artifacts[].instructionScope is only valid for instruction '{artifact.Id}'.");
            }
        }
    }

    private static bool IsPortableRelativePath(string value)
    {
        if (value.StartsWith('/') ||
            value.StartsWith("./", StringComparison.Ordinal) ||
            value.Contains('\\') ||
            value.Contains("../", StringComparison.Ordinal) ||
            value.Contains("/../", StringComparison.Ordinal) ||
            string.Equals(value, "..", StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }

    private static BundleArtifactDefinition ToDomainArtifact(BundleArtifactData data)
    {
        if (!ArtifactKindNames.TryParse(data.Kind, out var kind))
        {
            throw new InvalidOperationException($"bundle.artifacts[].kind '{data.Kind}' is not supported.");
        }

        if (!string.IsNullOrWhiteSpace(data.InstructionScope)
            && !InstructionScopeNames.TryParse(data.InstructionScope, out var _))
        {
            throw new InvalidOperationException($"bundle.artifacts[].instructionScope '{data.InstructionScope}' is not supported.");
        }

        InstructionScope? instructionScope = null;
        if (InstructionScopeNames.TryParse(data.InstructionScope, out var parsedInstructionScope))
        {
            instructionScope = parsedInstructionScope;
        }

        return new BundleArtifactDefinition(
            data.Id ?? string.Empty,
            kind,
            data.Path ?? string.Empty,
            instructionScope);
    }
}

internal sealed record BundleDefinition(
    string SchemaVersion,
    string? OutputPackagePath,
    DiscoverResult Discover,
    IReadOnlyList<BundleArtifactDefinition> Artifacts,
    BundleManifestMetadata Manifest);

internal sealed record BundleArtifactDefinition(
    string Id,
    ArtifactKind Kind,
    string Path,
    InstructionScope? InstructionScope);

internal sealed record BundleManifestMetadata(
    string Id,
    string Version,
    string Name,
    string? Description,
    string? Publisher,
    IReadOnlyList<string> Authors,
    string? License,
    string? Homepage,
    string? Repository,
    string? Documentation,
    string? MinClientVersion,
    IReadOnlyList<string> Tags,
    IReadOnlyList<PackageDependencyManifest> Dependencies);

internal sealed record BundleDefinitionData
{
    [JsonPropertyName("schemaVersion")]
    public string? SchemaVersion { get; init; }

    [JsonPropertyName("discover")]
    public ArtifactIndexFile? Discover { get; init; }

    [JsonPropertyName("artifacts")]
    public List<BundleArtifactData>? Artifacts { get; init; }

    [JsonPropertyName("output")]
    public string? Output { get; init; }

    [JsonPropertyName("manifest")]
    public BundleManifestMetadataData? Manifest { get; init; }
}

internal sealed record BundleArtifactData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    [JsonPropertyName("path")]
    public string? Path { get; init; }

    [JsonPropertyName("instructionScope")]
    public string? InstructionScope { get; init; }
}

internal sealed record BundleManifestMetadataData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("version")]
    public string? Version { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("publisher")]
    public string? Publisher { get; init; }

    [JsonPropertyName("authors")]
    public List<string>? Authors { get; init; }

    [JsonPropertyName("license")]
    public string? License { get; init; }

    [JsonPropertyName("homepage")]
    public string? Homepage { get; init; }

    [JsonPropertyName("repository")]
    public string? Repository { get; init; }

    [JsonPropertyName("documentation")]
    public string? Documentation { get; init; }

    [JsonPropertyName("minClientVersion")]
    public string? MinClientVersion { get; init; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; init; }

    [JsonPropertyName("dependencies")]
    public List<BundleDependencyData>? Dependencies { get; init; }
}

internal sealed record BundleDependencyData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("versionRange")]
    public string? VersionRange { get; init; }
}
