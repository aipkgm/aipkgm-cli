using System.Text.RegularExpressions;

namespace Aipkgm.Manifest;

public static partial class ManifestValidator
{
    private const string SupportedSchemaVersion = "1.0";

    /// <summary>
    /// Validates a package manifest using strict v1 rules.
    /// </summary>
    /// <param name="manifest">Manifest instance to validate.</param>
    /// <returns>Validation result containing zero or more errors.</returns>
    public static ManifestValidationResult Validate(PackageManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var errors = new List<string>();

        ValidateRoot(manifest, errors);
        ValidateMetadata(manifest, errors);
        ValidateDependencies(manifest.Dependencies, errors);
        ValidateArtifacts(manifest.Artifacts, errors);

        return new ManifestValidationResult(errors);
    }

    private static void ValidateRoot(PackageManifest manifest, List<string> errors)
    {
        if (!string.Equals(manifest.SchemaVersion, SupportedSchemaVersion, StringComparison.Ordinal))
        {
            errors.Add("schemaVersion must be '1.0'.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Id))
        {
            errors.Add("id is required.");
        }
        else if (!PackageIdRegex().IsMatch(manifest.Id))
        {
            errors.Add("id format is invalid.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            errors.Add("version is required.");
        }
        else if (!SemVerRegex().IsMatch(manifest.Version))
        {
            errors.Add("version must follow SemVer.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Name))
        {
            errors.Add("name is required.");
        }

        if (manifest.Artifacts is null || manifest.Artifacts.Count == 0)
        {
            errors.Add("artifacts must contain at least one entry.");
        }
    }

    private static void ValidateArtifacts(IReadOnlyList<ArtifactManifest> artifacts, List<string> errors)
    {
        if (artifacts is null)
        {
            return;
        }

        var seenArtifactIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var artifact in artifacts)
        {
            if (string.IsNullOrWhiteSpace(artifact.Id))
            {
                errors.Add("artifact.id is required.");
            }
            else if (!seenArtifactIds.Add(artifact.Id))
            {
                errors.Add($"artifact.id '{artifact.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(artifact.Path))
            {
                errors.Add($"artifact.path is required for '{artifact.Id}'.");
            }
            else if (!IsPortableRelativePath(artifact.Path))
            {
                errors.Add($"artifact.path '{artifact.Path}' is invalid.");
            }

            if (artifact.Integrity is not null
                && (string.IsNullOrWhiteSpace(artifact.Integrity)
                    || !ArtifactIntegrityRegex().IsMatch(artifact.Integrity)))
            {
                errors.Add($"artifact.integrity '{artifact.Integrity}' is invalid for '{artifact.Id}'.");
            }

            ValidateInstructionScope(artifact, errors);
            ValidateAgentScope(artifact, errors);
            ValidateAgentRole(artifact, errors);
            ValidateAppliesTo(artifact, errors);
        }
    }

    private static void ValidateInstructionScope(ArtifactManifest artifact, List<string> errors)
    {
        if (artifact.Kind == ArtifactKind.Instruction)
        {
            if (artifact.InstructionScope is null)
            {
                errors.Add($"artifact.instructionScope is required for instruction '{artifact.Id}'.");
            }

            return;
        }

        if (artifact.InstructionScope is not null)
        {
            errors.Add($"artifact.instructionScope is only valid for instruction '{artifact.Id}'.");
        }
    }

    private static void ValidateAgentScope(ArtifactManifest artifact, List<string> errors)
    {
        if (artifact.Kind == ArtifactKind.Agent)
        {
            if (artifact.AgentScope is AgentScope.Global && !IsRecognizedGlobalAgentPath(artifact.Path))
            {
                errors.Add($"artifact.path '{artifact.Path}' is not a supported global agent file for '{artifact.Id}'.");
            }

            return;
        }

        if (artifact.AgentScope is not null)
        {
            errors.Add($"artifact.agentScope is only valid for agent '{artifact.Id}'.");
        }
    }

    private static void ValidateAgentRole(ArtifactManifest artifact, List<string> errors)
    {
        if (artifact.Kind == ArtifactKind.Agent)
        {
            return;
        }

        if (artifact.AgentRole is not null)
        {
            errors.Add($"artifact.agentRole is only valid for agent '{artifact.Id}'.");
        }
    }

    private static void ValidateAppliesTo(ArtifactManifest artifact, List<string> errors)
    {
        if (artifact.Kind != ArtifactKind.Agent)
        {
            if (artifact.AppliesTo is not null)
            {
                errors.Add($"artifact.appliesTo is only valid for agent '{artifact.Id}'.");
            }

            return;
        }

        if (artifact.AppliesTo is null)
        {
            return;
        }

        if (artifact.AppliesTo.Count == 0)
        {
            errors.Add($"artifact.appliesTo must contain at least one entry for agent '{artifact.Id}'.");
            return;
        }

        var seenPatterns = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pattern in artifact.AppliesTo)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                errors.Add($"artifact.appliesTo entries must be non-empty for agent '{artifact.Id}'.");
                continue;
            }

            if (!seenPatterns.Add(pattern))
            {
                errors.Add($"artifact.appliesTo entry '{pattern}' is duplicated for agent '{artifact.Id}'.");
            }
        }
    }

    private static bool IsRecognizedGlobalAgentPath(string path)
    {
        var normalizedPath = path.Replace('\\', '/');
        if (normalizedPath.Contains('/', StringComparison.Ordinal))
        {
            return false;
        }

        return string.Equals(normalizedPath, "AGENTS.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "agents.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "claude.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "gemini.md", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateMetadata(PackageManifest manifest, List<string> errors)
    {
        if (manifest.Authors is not null)
        {
            foreach (var author in manifest.Authors)
            {
                if (string.IsNullOrWhiteSpace(author))
                {
                    errors.Add("authors entries must be non-empty.");
                }
            }
        }

        if (manifest.Tags is not null)
        {
            var seenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tag in manifest.Tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    errors.Add("tags entries must be non-empty.");
                }
                else if (!seenTags.Add(tag))
                {
                    errors.Add($"tag '{tag}' is duplicated.");
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(manifest.MinClientVersion)
            && !SemVerRegex().IsMatch(manifest.MinClientVersion))
        {
            errors.Add("minClientVersion must follow SemVer.");
        }

        ValidateOptionalUrl(manifest.Homepage, "homepage", errors);
        ValidateOptionalUrl(manifest.Repository, "repository", errors);
        ValidateOptionalUrl(manifest.Documentation, "documentation", errors);
    }

    private static void ValidateDependencies(IReadOnlyList<PackageDependencyManifest> dependencies, List<string> errors)
    {
        if (dependencies is null)
        {
            return;
        }

        var seenDependencyIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var dependency in dependencies)
        {
            if (string.IsNullOrWhiteSpace(dependency.Id))
            {
                errors.Add("dependency.id is required.");
            }
            else if (!PackageIdRegex().IsMatch(dependency.Id))
            {
                errors.Add($"dependency.id '{dependency.Id}' format is invalid.");
            }
            else if (!seenDependencyIds.Add(dependency.Id))
            {
                errors.Add($"dependency.id '{dependency.Id}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(dependency.VersionRange))
            {
                errors.Add($"dependency.versionRange is required for '{dependency.Id}'.");
            }
        }
    }

    private static void ValidateOptionalUrl(string? value, string fieldName, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out _))
        {
            errors.Add($"{fieldName} must be an absolute URI.");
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

    [GeneratedRegex("^[a-z0-9]+([.-][a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex PackageIdRegex();

    [GeneratedRegex("^\\d+\\.\\d+\\.\\d+(-[0-9A-Za-z.-]+)?(\\+[0-9A-Za-z.-]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SemVerRegex();

    [GeneratedRegex("^sha256:[0-9a-f]{64}$", RegexOptions.CultureInvariant)]
    private static partial Regex ArtifactIntegrityRegex();
}
