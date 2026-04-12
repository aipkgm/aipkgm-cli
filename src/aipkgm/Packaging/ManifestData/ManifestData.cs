using System.Text.Json.Serialization;

namespace Aipkgm.Packaging.ManifestData;

internal sealed record PackageManifestData
{
    [JsonPropertyName("schemaVersion")]
    public string? SchemaVersion { get; init; }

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
    public List<PackageDependencyManifestData>? Dependencies { get; init; }

    [JsonPropertyName("artifacts")]
    public List<ArtifactManifestData>? Artifacts { get; init; }
}

internal sealed record PackageDependencyManifestData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("versionRange")]
    public string? VersionRange { get; init; }
}

internal sealed record ArtifactManifestData
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    [JsonPropertyName("path")]
    public string? Path { get; init; }

    [JsonPropertyName("integrity")]
    public string? Integrity { get; init; }

    [JsonPropertyName("instructionScope")]
    public string? InstructionScope { get; init; }

    [JsonPropertyName("agentScope")]
    public string? AgentScope { get; init; }

    [JsonPropertyName("agentRole")]
    public string? AgentRole { get; init; }

    [JsonPropertyName("appliesTo")]
    public List<string>? AppliesTo { get; init; }
}

