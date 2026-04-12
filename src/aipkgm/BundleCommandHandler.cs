using System.Text.Json;
using System.Text.Json.Serialization;
using Aipkgm.Manifest;

namespace Aipkgm;

internal sealed class BundleCommandHandler
{
    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ArtifactMetadataInference _artifactMetadataInference;

    public BundleCommandHandler()
        : this(new ArtifactMetadataInference())
    {
    }

    public BundleCommandHandler(ArtifactMetadataInference artifactMetadataInference)
    {
        ArgumentNullException.ThrowIfNull(artifactMetadataInference);
        _artifactMetadataInference = artifactMetadataInference;
    }

    public int Execute(BundleCommandOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var discoverPath = Path.GetFullPath(options.DiscoverPath);
        var discoverDirectory = Path.GetDirectoryName(discoverPath)
            ?? throw new InvalidOperationException("Discover file directory cannot be resolved.");

        var discover = FilterUnknownArtifacts(ReadDiscoverFile(discoverPath));
        var artifacts = BuildArtifactsFromDiscover(discover, options.InferMetadata);
        var outputPath = ResolveOutputPath(discoverDirectory, options);

        if (File.Exists(outputPath))
        {
            throw new InvalidOperationException($"Bundle definition already exists: '{outputPath}'.");
        }

        var bundleDirectory = Path.GetDirectoryName(outputPath)
            ?? throw new InvalidOperationException("Bundle output directory cannot be resolved.");

        var content = new BundleDefinitionData
        {
            SchemaVersion = "1.0",
            Discover = discover,
            Artifacts = artifacts.Select(ToData).ToList(),
            Manifest = new BundleManifestMetadataData
            {
                Id = options.Id,
                Version = options.Version,
                Name = options.Name,
                Description = string.Empty,
                Publisher = string.Empty,
                Authors = [],
                License = string.Empty,
                Homepage = string.Empty,
                Repository = string.Empty,
                Documentation = string.Empty,
                MinClientVersion = string.Empty,
                Tags = [],
                Dependencies = []
            }
        };

        Directory.CreateDirectory(bundleDirectory);
        File.WriteAllText(outputPath, JsonSerializer.Serialize(content, _serializerOptions));

        Console.WriteLine($"Bundle definition created: {outputPath}");
        return 0;
    }

    private static string ResolveOutputPath(string discoverDirectory, BundleCommandOptions options)
    {
        return string.IsNullOrWhiteSpace(options.OutputPath)
            ? Path.Combine(discoverDirectory, $"{options.Name}.{options.Version}.bundle.json")
            : Path.GetFullPath(options.OutputPath);
    }

    private static ArtifactIndexFile FilterUnknownArtifacts(ArtifactIndexFile discover)
    {
        var filteredArtifacts = discover.Artifacts
            .Where(static entry => !string.Equals(entry.Key, "unknown", StringComparison.Ordinal))
            .ToDictionary();

        return discover with { Artifacts = filteredArtifacts };
    }

    private static ArtifactIndexFile ReadDiscoverFile(string discoverPath)
    {
        if (!File.Exists(discoverPath))
        {
            throw new FileNotFoundException($"Discover file not found: '{discoverPath}'.", discoverPath);
        }

        try
        {
            var json = File.ReadAllText(discoverPath);
            return JsonSerializer.Deserialize<ArtifactIndexFile>(json, _serializerOptions)
                ?? throw new InvalidOperationException("Discover file content is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Invalid JSON discover format.", ex);
        }
    }

    private List<BundleArtifactDefinition> BuildArtifactsFromDiscover(ArtifactIndexFile discover, bool inferMetadata)
    {
        var artifacts = new List<BundleArtifactDefinition>();

        foreach (var (kind, entries) in discover.Artifacts)
        {
            if (!ArtifactKindNames.TryParse(kind, out var artifactKind))
            {
                continue;
            }

            foreach (var entry in entries)
            {
                var instructionScope = TryParseInstructionScope(entry.InstructionScope, entry.Path);
                var agentScope = TryParseAgentScope(entry.AgentScope, entry.Path);

                if (inferMetadata)
                {
                    var inferred = _artifactMetadataInference.Infer(entry.Path, artifactKind);
                    instructionScope ??= inferred.InstructionScope;
                    agentScope ??= inferred.AgentScope;
                }

                artifacts.Add(new BundleArtifactDefinition(
                    DeriveArtifactId(entry.Path),
                    artifactKind,
                    entry.Path,
                    instructionScope,
                    agentScope));
            }
        }

        return artifacts;
    }

    private static InstructionScope? TryParseInstructionScope(string? value, string path)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (InstructionScopeNames.TryParse(value, out var instructionScope))
        {
            return instructionScope;
        }

        throw new InvalidOperationException($"Unsupported instruction scope '{value}' for discover entry '{path}'.");
    }

    private static AgentScope? TryParseAgentScope(string? value, string path)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (AgentScopeNames.TryParse(value, out var agentScope))
        {
            return agentScope;
        }

        throw new InvalidOperationException($"Unsupported agent scope '{value}' for discover entry '{path}'.");
    }

    private static BundleArtifactData ToData(BundleArtifactDefinition artifact)
    {
        return new BundleArtifactData
        {
            Id = artifact.Id,
            Kind = ArtifactKindNames.ToValue(artifact.Kind),
            Path = artifact.Path,
            InstructionScope = artifact.InstructionScope is null
                ? null
                : InstructionScopeNames.ToValue(artifact.InstructionScope.Value),
            AgentScope = artifact.AgentScope is null
                ? null
                : AgentScopeNames.ToValue(artifact.AgentScope.Value),
            AgentRole = artifact.AgentRole is null
                ? null
                : AgentRoleNames.ToValue(artifact.AgentRole.Value),
            AppliesTo = artifact.AppliesTo?.ToList()
        };
    }

    private static string DeriveArtifactId(string relativePath)
    {
        var trimmed = relativePath.TrimEnd('/');

        var lastSlash = trimmed.LastIndexOf('/');
        var fileNameStart = lastSlash + 1;
        var fileName = trimmed[fileNameStart..];
        var firstDot = fileName.IndexOf('.');
        if (firstDot >= 0)
        {
            trimmed = string.Concat(trimmed.AsSpan(0, fileNameStart), fileName.AsSpan(0, firstDot));
        }

        return trimmed
            .Replace('/', '.')
            .Replace('\\', '.')
            .ToLowerInvariant();
    }
}
