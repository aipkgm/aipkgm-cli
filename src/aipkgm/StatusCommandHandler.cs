using Aipkgm.Packaging;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class StatusCommandHandler
{
    private readonly InstallationStateStore _stateStore;

    public StatusCommandHandler()
        : this(new InstallationStateStore())
    {
    }

    public StatusCommandHandler(InstallationStateStore stateStore)
    {
        ArgumentNullException.ThrowIfNull(stateStore);

        _stateStore = stateStore;
    }

    public int Execute(StatusOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var repositoryPath = Path.GetFullPath(options.RepositoryPath);
        if (!Directory.Exists(repositoryPath))
        {
            throw new DirectoryNotFoundException($"Repository directory not found: '{repositoryPath}'.");
        }

        var stateDirectoryPath = Path.Combine(repositoryPath, ".aipkgm");
        if (!Directory.Exists(stateDirectoryPath))
        {
            throw new InvalidOperationException($"Repository is not initialized. Run 'aipkgm repository init --path {repositoryPath}'.");
        }

        var state = _stateStore.Read(repositoryPath);
        if (state.Packages.Count == 0)
        {
            WriteStatus([], options);
            return 0;
        }

        var packageStatuses = state.Packages
            .Select(package => CreatePackageStatus(repositoryPath, package, options.CheckIntegrity))
            .ToList();

        WriteStatus(packageStatuses, options);
        return 0;
    }

    private static InstalledPackageStatus CreatePackageStatus(string repositoryPath, InstalledPackageState package, bool checkIntegrity)
    {
        var files = package.Files
            .Select(file => CreateFileStatus(repositoryPath, file, checkIntegrity))
            .ToList();

        var packageStatus = checkIntegrity ? DeterminePackageStatus(files) : (IntegrityStatus?)null;
        return new InstalledPackageStatus(package.PackageId, package.PackageVersion, package.Target, files, packageStatus);
    }

    private static InstalledFileStatus CreateFileStatus(string repositoryPath, InstalledFileState file, bool checkIntegrity)
    {
        if (!checkIntegrity)
        {
            return new InstalledFileStatus(file.ArtifactId, file.Destination, null);
        }

        var deployedPath = Path.Combine(repositoryPath, file.Destination.Replace('/', Path.DirectorySeparatorChar));
        if (!ArtifactIntegrityCalculator.TryComputeForPath(deployedPath, out var currentIntegrity))
        {
            return new InstalledFileStatus(file.ArtifactId, file.Destination, IntegrityStatus.Missing);
        }

        if (string.IsNullOrWhiteSpace(file.Integrity))
        {
            return new InstalledFileStatus(file.ArtifactId, file.Destination, IntegrityStatus.Unknown);
        }

        return new InstalledFileStatus(
            file.ArtifactId,
            file.Destination,
            string.Equals(currentIntegrity, file.Integrity, StringComparison.Ordinal)
                ? IntegrityStatus.Original
                : IntegrityStatus.Modified);
    }

    private static IntegrityStatus DeterminePackageStatus(IReadOnlyList<InstalledFileStatus> files)
    {
        if (files.Any(file => file.Status is IntegrityStatus.Modified or IntegrityStatus.Missing))
        {
            return IntegrityStatus.Modified;
        }

        if (files.Any(file => file.Status == IntegrityStatus.Unknown))
        {
            return IntegrityStatus.Unknown;
        }

        return IntegrityStatus.Original;
    }

    private static void WriteStatus(IReadOnlyList<InstalledPackageStatus> packageStatuses, StatusOptions options)
    {
        if (string.Equals(options.Format, StatusFormats.Json, StringComparison.Ordinal))
        {
            var output = new StatusOutputJson
            {
                Packages = packageStatuses.Select(static package => new StatusPackageJson
                {
                    PackageId = package.PackageId,
                    PackageVersion = package.PackageVersion,
                    Target = package.Target,
                    Status = package.Status?.ToString(),
                    Files = package.Files.Select(static file => new StatusFileJson
                    {
                        ArtifactId = file.ArtifactId,
                        Destination = file.Destination,
                        Status = file.Status?.ToString()
                    }).ToList()
                }).ToList()
            };

            Console.WriteLine(JsonSerializer.Serialize(output, StatusJsonSerializerOptions.Value));
            return;
        }

        var checkIntegrity = options.CheckIntegrity;

        if (packageStatuses.Count == 0)
        {
            Console.WriteLine("No installed packages found.");
            return;
        }

        foreach (var package in packageStatuses)
        {
            Console.WriteLine(checkIntegrity
                ? $"{package.PackageId}@{package.PackageVersion} target={package.Target} items={package.Files.Count} status={package.Status}"
                : $"{package.PackageId}@{package.PackageVersion} target={package.Target} items={package.Files.Count}");

            foreach (var file in package.Files)
            {
                Console.WriteLine(checkIntegrity
                    ? $"  {file.Status,-8} {file.Destination} ({file.ArtifactId})"
                    : $"  {file.Destination} ({file.ArtifactId})");
            }
        }
    }

    private sealed record InstalledPackageStatus(
        string PackageId,
        string PackageVersion,
        string Target,
        IReadOnlyList<InstalledFileStatus> Files,
        IntegrityStatus? Status);

    private sealed record InstalledFileStatus(
        string ArtifactId,
        string Destination,
        IntegrityStatus? Status);

    private enum IntegrityStatus
    {
        Original,
        Modified,
        Missing,
        Unknown
    }
}

internal static class StatusFormats
{
    public const string Text = "text";
    public const string Json = "json";
}

internal static class StatusJsonSerializerOptions
{
    public static readonly JsonSerializerOptions Value = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}

internal sealed class StatusOutputJson
{
    [JsonPropertyName("packages")]
    public List<StatusPackageJson> Packages { get; init; } = [];
}

internal sealed class StatusPackageJson
{
    [JsonPropertyName("packageId")]
    public string PackageId { get; init; } = string.Empty;

    [JsonPropertyName("packageVersion")]
    public string PackageVersion { get; init; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("files")]
    public List<StatusFileJson> Files { get; init; } = [];
}

internal sealed class StatusFileJson
{
    [JsonPropertyName("artifactId")]
    public string ArtifactId { get; init; } = string.Empty;

    [JsonPropertyName("destination")]
    public string Destination { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string? Status { get; init; }
}
