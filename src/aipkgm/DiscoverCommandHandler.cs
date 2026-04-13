using System.Text.Json;
using System.Text.Json.Serialization;
using Aipkgm.Manifest;

namespace Aipkgm;

internal sealed class DiscoverCommandHandler
{
    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ArtifactMetadataInference _artifactMetadataInference;

    public DiscoverCommandHandler()
        : this(new ArtifactMetadataInference())
    {
    }

    public DiscoverCommandHandler(ArtifactMetadataInference artifactMetadataInference)
    {
        ArgumentNullException.ThrowIfNull(artifactMetadataInference);
        _artifactMetadataInference = artifactMetadataInference;
    }

    public int Execute(DiscoverOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.SourceDirectory))
        {
            throw new ArgumentException("Source directory is required.", nameof(options));
        }

        var sourceDirectory = Path.GetFullPath(options.SourceDirectory);
        if (!Directory.Exists(sourceDirectory))
        {
            throw new DirectoryNotFoundException($"Source directory not found: '{sourceDirectory}'.");
        }

        var outputPath = options.WriteToStdout
            ? null
            : ResolveOutputPath(sourceDirectory, options.OutputDirectory, options.Name);

        var skillDirectories = CollectSkillDirectories(sourceDirectory);
        var groups = new Dictionary<string, List<ArtifactIndexEntry>>();

        foreach (var skillDir in skillDirectories)
        {
            var relativePath = ToRelativePath(sourceDirectory, skillDir);
            AddToGroup(groups, ArtifactKindNames.ToValue(ArtifactKind.Skill), new ArtifactIndexEntry(relativePath, "skill-folder"));
        }

        foreach (var filePath in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            var fullPath = Path.GetFullPath(filePath);

            if (outputPath is not null && string.Equals(fullPath, outputPath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (IsInsideSkillDirectory(fullPath, skillDirectories))
            {
                continue;
            }

            var relativePath = ToRelativePath(sourceDirectory, filePath);

            if (TryClassify(relativePath, out var classification))
            {
                var resolvedClassification = classification!;
                var metadata = options.InferMetadata
                    ? _artifactMetadataInference.Infer(relativePath, resolvedClassification.Kind)
                    : ArtifactMetadataInferenceResult.Empty;

                AddToGroup(
                    groups,
                    ArtifactKindNames.ToValue(resolvedClassification.Kind),
                    new ArtifactIndexEntry(
                        relativePath,
                        resolvedClassification.Source,
                        metadata.InstructionScope is null ? null : InstructionScopeNames.ToValue(metadata.InstructionScope.Value),
                        metadata.AgentScope is null ? null : AgentScopeNames.ToValue(metadata.AgentScope.Value)));
            }
            else
            {
                AddToGroup(groups, "unknown", new ArtifactIndexEntry(relativePath, "unclassified"));
            }
        }

        foreach (var entries in groups.Values)
        {
            entries.Sort(static (left, right) => string.Compare(left.Path, right.Path, StringComparison.Ordinal));
        }

        var orderedArtifacts = new Dictionary<string, IReadOnlyList<ArtifactIndexEntry>>();
        foreach (var kv in groups.OrderBy(static kv => kv.Key == "unknown" ? 1 : 0).ThenBy(static kv => kv.Key, StringComparer.Ordinal))
        {
            orderedArtifacts[kv.Key] = kv.Value;
        }

        var indexFile = new ArtifactIndexFile(
            "1.0",
            sourceDirectory,
            outputPath is null ? "-" : ToRelativePath(sourceDirectory, outputPath),
            orderedArtifacts);

        var json = JsonSerializer.Serialize(indexFile, _serializerOptions);

        if (outputPath is null)
        {
            Console.Out.WriteLine(json);
            return 0;
        }

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        File.WriteAllText(outputPath, json);

        var classified = groups.Where(kv => kv.Key != "unknown").Sum(kv => kv.Value.Count);
        var unknownCount = groups.TryGetValue("unknown", out var unknowns) ? unknowns.Count : 0;

        Console.WriteLine($"Discovered {classified} artifact(s). Unknown: {unknownCount}. Output: {outputPath}");

        return 0;
    }

    /// <summary>
    /// Finds all directories that contain a SKILL.md file, indicating a skill artifact root.
    /// </summary>
    private static List<string> CollectSkillDirectories(string sourceDirectory)
    {
        var skillDirs = new List<string>();

        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "SKILL.md", SearchOption.AllDirectories))
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(file));
            if (dir is not null)
            {
                skillDirs.Add(dir);
            }
        }

        return skillDirs;
    }

    private static bool IsInsideSkillDirectory(string fullPath, List<string> skillDirectories)
    {
        foreach (var skillDir in skillDirectories)
        {
            if (fullPath.StartsWith(skillDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || string.Equals(fullPath, skillDir, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddToGroup(Dictionary<string, List<ArtifactIndexEntry>> groups, string kind, ArtifactIndexEntry entry)
    {
        if (!groups.TryGetValue(kind, out var list))
        {
            list = [];
            groups[kind] = list;
        }

        list.Add(entry);
    }

    private static bool TryClassify(string relativePath, out ArtifactClassification? classification)
    {
        if (TryClassifyByFolder(relativePath, out classification))
        {
            return true;
        }

        if (TryClassifyByFileName(relativePath, out classification))
        {
            return true;
        }

        classification = null;
        return false;
    }

    private static bool TryClassifyByFolder(string relativePath, out ArtifactClassification? classification)
    {
        var segments = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var segment in segments)
        {
            if (string.Equals(segment, "instructions", StringComparison.OrdinalIgnoreCase))
            {
                classification = new ArtifactClassification(ArtifactKind.Instruction, "folder");
                return true;
            }

            if (string.Equals(segment, "agents", StringComparison.OrdinalIgnoreCase))
            {
                classification = new ArtifactClassification(ArtifactKind.Agent, "folder");
                return true;
            }

            if (string.Equals(segment, "prompts", StringComparison.OrdinalIgnoreCase))
            {
                classification = new ArtifactClassification(ArtifactKind.Prompt, "folder");
                return true;
            }
        }

        classification = null;
        return false;
    }

    private static bool TryClassifyByFileName(string relativePath, out ArtifactClassification? classification)
    {
        if (IsKnownGlobalAgentPath(relativePath))
        {
            classification = new ArtifactClassification(ArtifactKind.Agent, "root-filename");
            return true;
        }

        var fileName = Path.GetFileName(relativePath);

        if (fileName.EndsWith(".instructions.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "copilot-instructions.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "copilot.instructions.md", StringComparison.OrdinalIgnoreCase))
        {
            classification = new ArtifactClassification(ArtifactKind.Instruction, "filename");
            return true;
        }

        if (fileName.EndsWith(".agent.md", StringComparison.OrdinalIgnoreCase))
        {
            classification = new ArtifactClassification(ArtifactKind.Agent, "filename");
            return true;
        }

        if (fileName.EndsWith(".prompt.md", StringComparison.OrdinalIgnoreCase))
        {
            classification = new ArtifactClassification(ArtifactKind.Prompt, "filename");
            return true;
        }

        if (fileName.EndsWith(".skill.md", StringComparison.OrdinalIgnoreCase))
        {
            classification = new ArtifactClassification(ArtifactKind.Skill, "filename");
            return true;
        }

        classification = null;
        return false;
    }

    private static bool IsKnownGlobalAgentPath(string relativePath)
    {
        var normalizedPath = relativePath.Replace('\\', '/');
        if (normalizedPath.Contains('/', StringComparison.Ordinal))
        {
            return false;
        }

        return string.Equals(normalizedPath, "AGENTS.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "agents.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "claude.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "gemini.md", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveOutputPath(string sourceDirectory, string? outputDirectory, string? name)
    {
        var resolvedName = string.IsNullOrWhiteSpace(name)
            ? DateTime.Now.ToString("yyyyMMddHHmm")
            : name;

        var resolvedOutputDirectory = string.IsNullOrWhiteSpace(outputDirectory)
            ? sourceDirectory
            : Path.IsPathFullyQualified(outputDirectory)
                ? Path.GetFullPath(outputDirectory)
                : Path.GetFullPath(Path.Combine(sourceDirectory, outputDirectory));

        return Path.Combine(resolvedOutputDirectory, $"{resolvedName}.discover.json");
    }

    private static string ToRelativePath(string sourceDirectory, string path)
    {
        var relativePath = Path.GetRelativePath(sourceDirectory, path);
        return relativePath.Replace('\\', '/');
    }

    private sealed record ArtifactClassification(ArtifactKind Kind, string Source);
}

internal sealed record ArtifactIndexFile(
    string SchemaVersion,
    string Source,
    string Output,
    IReadOnlyDictionary<string, IReadOnlyList<ArtifactIndexEntry>> Artifacts);

internal sealed record ArtifactIndexEntry(string Path, string Source, string? InstructionScope = null, string? AgentScope = null);
