using System.IO.Compression;
using System.Text.RegularExpressions;
using Aipkgm.Manifest;

namespace Aipkgm.Packaging;

internal static class AgentSkillSpecificationValidator
{
    private static readonly Regex SkillNameRegex = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    public static IReadOnlyList<string> ValidateDirectory(string sourceDirectory, ArtifactManifest artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);

        if (artifact.Kind != ArtifactKind.Skill)
        {
            return [];
        }

        var skillRootPath = Path.Combine(sourceDirectory, artifact.Path.Replace('/', Path.DirectorySeparatorChar));
        return ValidateSkillRoot(skillRootPath, artifact.Path, static path => File.ReadAllText(path));
    }

    public static IReadOnlyList<string> ValidateArchive(ZipArchive archive, ArtifactManifest artifact)
    {
        ArgumentNullException.ThrowIfNull(archive);
        ArgumentNullException.ThrowIfNull(artifact);

        if (artifact.Kind != ArtifactKind.Skill)
        {
            return [];
        }

        var skillRootPath = artifact.Path.TrimEnd('/');
        return ValidateSkillRoot(skillRootPath, artifact.Path, path => ReadArchiveEntryText(archive, path));
    }

    private static IReadOnlyList<string> ValidateSkillRoot(string skillRootPath, string artifactPath, Func<string, string?> readText)
    {
        var errors = new List<string>();
        var normalizedSkillRootPath = skillRootPath.Replace('\\', '/').TrimEnd('/');
        var skillDocumentPath = $"{normalizedSkillRootPath}/SKILL.md";
        var skillDocument = readText(skillDocumentPath);
        if (skillDocument is null)
        {
            errors.Add($"skill artifact '{artifactPath}' must contain 'SKILL.md'.");
            return errors;
        }

        var directoryName = GetDirectoryName(normalizedSkillRootPath);
        errors.AddRange(ValidateSkillDocument(skillDocument, directoryName, artifactPath));
        return errors;
    }

    private static IEnumerable<string> ValidateSkillDocument(string skillDocument, string directoryName, string artifactPath)
    {
        if (!TryParseFrontmatter(skillDocument, out var frontmatter, out var parseErrors))
        {
            foreach (var error in parseErrors)
            {
                yield return $"skill artifact '{artifactPath}' {error}";
            }

            yield break;
        }

        if (!frontmatter.TryGetValue("name", out var name) || string.IsNullOrWhiteSpace(name))
        {
            yield return $"skill artifact '{artifactPath}' must declare a non-empty 'name' field in SKILL.md frontmatter.";
        }
        else
        {
            if (name.Length > 64)
            {
                yield return $"skill artifact '{artifactPath}' has a 'name' field longer than 64 characters.";
            }

            if (!SkillNameRegex.IsMatch(name))
            {
                yield return $"skill artifact '{artifactPath}' has an invalid 'name' field. Agent Skills names must use lowercase letters, numbers, and single hyphens only.";
            }

            if (!string.Equals(name, directoryName, StringComparison.Ordinal))
            {
                yield return $"skill artifact '{artifactPath}' must use a 'name' field that matches the parent directory '{directoryName}'.";
            }
        }

        if (!frontmatter.TryGetValue("description", out var description) || string.IsNullOrWhiteSpace(description))
        {
            yield return $"skill artifact '{artifactPath}' must declare a non-empty 'description' field in SKILL.md frontmatter.";
        }
        else if (description.Length > 1024)
        {
            yield return $"skill artifact '{artifactPath}' has a 'description' field longer than 1024 characters.";
        }

        if (frontmatter.TryGetValue("compatibility", out var compatibility))
        {
            if (string.IsNullOrWhiteSpace(compatibility))
            {
                yield return $"skill artifact '{artifactPath}' has an empty 'compatibility' field.";
            }
            else if (compatibility.Length > 500)
            {
                yield return $"skill artifact '{artifactPath}' has a 'compatibility' field longer than 500 characters.";
            }
        }

        if (frontmatter.TryGetValue("license", out var license) && string.IsNullOrWhiteSpace(license))
        {
            yield return $"skill artifact '{artifactPath}' has an empty 'license' field.";
        }

        if (frontmatter.TryGetValue("allowed-tools", out var allowedTools) && string.IsNullOrWhiteSpace(allowedTools))
        {
            yield return $"skill artifact '{artifactPath}' has an empty 'allowed-tools' field.";
        }
    }

    private static bool TryParseFrontmatter(string text, out Dictionary<string, string> frontmatter, out List<string> errors)
    {
        frontmatter = new Dictionary<string, string>(StringComparer.Ordinal);
        errors = [];

        var normalizedText = text.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalizedText.Split('\n');
        if (lines.Length == 0 || !string.Equals(lines[0].Trim(), "---", StringComparison.Ordinal))
        {
            errors.Add("must start with YAML frontmatter delimited by '---'.");
            return false;
        }

        var closingIndex = -1;
        for (var i = 1; i < lines.Length; i++)
        {
            if (string.Equals(lines[i].Trim(), "---", StringComparison.Ordinal))
            {
                closingIndex = i;
                break;
            }
        }

        if (closingIndex < 0)
        {
            errors.Add("must close YAML frontmatter with a second '---' line.");
            return false;
        }

        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        var topLevelKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "name",
            "description",
            "license",
            "compatibility",
            "metadata",
            "allowed-tools"
        };

        var currentSection = string.Empty;
        for (var i = 1; i < closingIndex; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (char.IsWhiteSpace(line[0]))
            {
                if (!string.Equals(currentSection, "metadata", StringComparison.Ordinal))
                {
                    errors.Add($"has unsupported nested YAML content on line {i + 1}.");
                    continue;
                }

                var trimmedLine = line.Trim();
                if (!TrySplitKeyValue(trimmedLine, out var metadataKey, out var metadataValue))
                {
                    errors.Add($"has an invalid metadata entry on line {i + 1}.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(metadataKey) || string.IsNullOrWhiteSpace(metadataValue))
                {
                    errors.Add($"has an invalid metadata entry on line {i + 1}.");
                    continue;
                }

                metadata[metadataKey] = Unquote(metadataValue);
                continue;
            }

            currentSection = string.Empty;
            if (!TrySplitKeyValue(line, out var key, out var value))
            {
                errors.Add($"has an invalid frontmatter entry on line {i + 1}.");
                continue;
            }

            if (!topLevelKeys.Contains(key))
            {
                errors.Add($"declares unsupported frontmatter field '{key}'.");
                continue;
            }

            if (string.Equals(key, "metadata", StringComparison.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    errors.Add("must declare 'metadata' as a mapping, not as a scalar value.");
                    continue;
                }

                currentSection = "metadata";
                continue;
            }

            frontmatter[key] = Unquote(value);
        }

        if (metadata.Count > 0)
        {
            foreach (var pair in metadata)
            {
                frontmatter[$"metadata.{pair.Key}"] = pair.Value;
            }
        }

        return errors.Count == 0;
    }

    private static bool TrySplitKeyValue(string line, out string key, out string value)
    {
        var separatorIndex = line.IndexOf(':');
        if (separatorIndex <= 0)
        {
            key = string.Empty;
            value = string.Empty;
            return false;
        }

        key = line[..separatorIndex].Trim();
        value = line[(separatorIndex + 1)..].Trim();
        return !string.IsNullOrWhiteSpace(key);
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2)
        {
            var first = value[0];
            var last = value[^1];
            if ((first == '"' && last == '"') || (first == '\'' && last == '\''))
            {
                return value[1..^1];
            }
        }

        return value;
    }

    private static string GetDirectoryName(string path)
    {
        var normalizedPath = path.TrimEnd('/');
        var lastSeparatorIndex = normalizedPath.LastIndexOf('/');
        return lastSeparatorIndex >= 0
            ? normalizedPath[(lastSeparatorIndex + 1)..]
            : normalizedPath;
    }

    private static string? ReadArchiveEntryText(ZipArchive archive, string entryPath)
    {
        var entry = archive.GetEntry(entryPath);
        if (entry is null)
        {
            return null;
        }

        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
