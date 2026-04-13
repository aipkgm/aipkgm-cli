using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class InstallationStateStore
{
    private const string StateDirectoryName = ".aipkgm";
    private const string StateFileName = "installations.json";

    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public InstallationState Read(string repositoryPath)
    {
        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        var fullRepositoryPath = Path.GetFullPath(repositoryPath);
        var stateFilePath = GetStateFilePath(fullRepositoryPath);

        if (!File.Exists(stateFilePath))
        {
            return new InstallationState([]);
        }

        using var stream = File.OpenRead(stateFilePath);
        var state = JsonSerializer.Deserialize<InstallationState>(stream, _serializerOptions);
        if (state is null)
        {
            return new InstallationState([]);
        }

        var normalizedPackages = state.Packages
            .Select(static package => package with { Target = InstallTargetResolver.Normalize(package.Target) })
            .ToList();

        return new InstallationState(normalizedPackages);
    }

    public void Write(string repositoryPath, InstallationState state)
    {
        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        ArgumentNullException.ThrowIfNull(state);

        var fullRepositoryPath = Path.GetFullPath(repositoryPath);
        var stateDirectoryPath = Path.Combine(fullRepositoryPath, StateDirectoryName);
        Directory.CreateDirectory(stateDirectoryPath);

        var normalized = new InstallationState(
            state.Packages
                .OrderBy(p => p.PackageId, StringComparer.Ordinal)
                .ThenBy(p => p.Target, StringComparer.Ordinal)
                .ThenBy(p => p.PackageVersion, StringComparer.Ordinal)
                .Select(p => p with
                {
                    Files = p.Files
                        .OrderBy(f => f.Destination, StringComparer.Ordinal)
                        .ThenBy(f => f.ArtifactId, StringComparer.Ordinal)
                        .ToList()
                })
                .ToList());

        var stateFilePath = GetStateFilePath(fullRepositoryPath);
        using var stream = File.Create(stateFilePath);
        JsonSerializer.Serialize(stream, normalized, _serializerOptions);
    }

    private static string GetStateFilePath(string repositoryPath)
    {
        return Path.Combine(repositoryPath, StateDirectoryName, StateFileName);
    }
}

internal sealed record InstallationState(
    IReadOnlyList<InstalledPackageState> Packages);

internal sealed record InstalledPackageState(
    string PackageId,
    string PackageVersion,
    string Target,
    string PackagePath,
    IReadOnlyList<InstalledFileState> Files);

internal sealed record InstalledFileState(
    string ArtifactId,
    string Destination,
    string? Integrity = null);
