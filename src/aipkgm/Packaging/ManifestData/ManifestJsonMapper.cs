using Aipkgm.Manifest;

namespace Aipkgm.Packaging.ManifestData;

internal static class ManifestJsonMapper
{
    public static PackageManifest ToDomain(PackageManifestData data)
    {
        return new PackageManifest(
            data.SchemaVersion ?? string.Empty,
            data.Id ?? string.Empty,
            data.Version ?? string.Empty,
            data.Name ?? string.Empty,
            data.Description,
            data.Publisher,
            data.Authors?.Where(static value => value is not null).Select(static value => value!).ToList() ?? [],
            data.License,
            data.Homepage,
            data.Repository,
            data.Documentation,
            data.MinClientVersion,
            data.Tags?.Where(static value => value is not null).Select(static value => value!).ToList() ?? [],
            data.Dependencies?.Select(ToDomain).ToList() ?? [],
            data.Artifacts?.Select(ToDomain).ToList() ?? []);
    }

    public static PackageManifestData ToData(PackageManifest manifest)
    {
        return new PackageManifestData
        {
            SchemaVersion = manifest.SchemaVersion,
            Id = manifest.Id,
            Version = manifest.Version,
            Name = manifest.Name,
            Description = manifest.Description,
            Publisher = manifest.Publisher,
            Authors = manifest.Authors.ToList(),
            License = manifest.License,
            Homepage = manifest.Homepage,
            Repository = manifest.Repository,
            Documentation = manifest.Documentation,
            MinClientVersion = manifest.MinClientVersion,
            Tags = manifest.Tags.ToList(),
            Dependencies = manifest.Dependencies.Select(ToData).ToList(),
            Artifacts = manifest.Artifacts.Select(ToData).ToList()
        };
    }

    private static PackageDependencyManifest ToDomain(PackageDependencyManifestData data)
    {
        return new PackageDependencyManifest(
            data.Id ?? string.Empty,
            data.VersionRange ?? string.Empty);
    }

    private static PackageDependencyManifestData ToData(PackageDependencyManifest dependency)
    {
        return new PackageDependencyManifestData
        {
            Id = dependency.Id,
            VersionRange = dependency.VersionRange
        };
    }

    private static ArtifactManifest ToDomain(ArtifactManifestData data)
    {
        return new ArtifactManifest(
            data.Id ?? string.Empty,
            ParseArtifactKind(data.Kind),
            data.Path ?? string.Empty,
            data.Integrity,
            ParseInstructionScope(data.InstructionScope),
            ParseAgentScope(data.AgentScope),
            ParseAgentRole(data.AgentRole),
            data.AppliesTo?.Where(static value => value is not null).Select(static value => value!).ToList());
    }

    private static ArtifactManifestData ToData(ArtifactManifest artifact)
    {
        return new ArtifactManifestData
        {
            Id = artifact.Id,
            Kind = artifact.Kind.ToString().ToLowerInvariant(),
            Path = artifact.Path,
            Integrity = artifact.Integrity,
            InstructionScope = artifact.InstructionScope?.ToString().ToLowerInvariant(),
            AgentScope = artifact.AgentScope?.ToString().ToLowerInvariant(),
            AgentRole = artifact.AgentRole?.ToString().ToLowerInvariant(),
            AppliesTo = artifact.AppliesTo?.ToList()
        };
    }

    private static ArtifactKind ParseArtifactKind(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException("artifact.kind is required.");
        }

        return value.ToLowerInvariant() switch
        {
            "instruction" => ArtifactKind.Instruction,
            "agent" => ArtifactKind.Agent,
            "skill" => ArtifactKind.Skill,
            "prompt" => ArtifactKind.Prompt,
            _ => throw new InvalidDataException($"artifact.kind '{value}' is not supported.")
        };
    }

    private static InstructionScope? ParseInstructionScope(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.ToLowerInvariant() switch
        {
            "global" => InstructionScope.Global,
            "additional" => InstructionScope.Additional,
            _ => throw new InvalidDataException($"artifact.instructionScope '{value}' is not supported.")
        };
    }

    private static AgentScope? ParseAgentScope(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.ToLowerInvariant() switch
        {
            "global" => AgentScope.Global,
            "additional" => AgentScope.Additional,
            _ => throw new InvalidDataException($"artifact.agentScope '{value}' is not supported.")
        };
    }

    private static AgentRole? ParseAgentRole(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.ToLowerInvariant() switch
        {
            "primary" => AgentRole.Primary,
            "subagent" => AgentRole.Subagent,
            _ => throw new InvalidDataException($"artifact.agentRole '{value}' is not supported.")
        };
    }
}
