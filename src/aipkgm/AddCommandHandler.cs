using Aipkgm.Manifest;
using Aipkgm.Packaging;

namespace Aipkgm;

internal sealed class AddCommandHandler
{
    private static readonly IReadOnlyDictionary<string, InstallTargetProfile> _targetProfiles =
        new Dictionary<string, InstallTargetProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["copilot"] = new InstallTargetProfile(".github"),
            ["cursor"] = new InstallTargetProfile(".cursor"),
            ["cline"] = new InstallTargetProfile(".cline")
        };

    private readonly AipkgPackageReader _packageReader;
    private readonly AipkgPackageArtifactExtractor _artifactExtractor;
    private readonly InstallationStateStore _stateStore;
    private readonly SourceConfigurationStore _sourceStore;
    private readonly PackageIndexReader _indexReader;

    public AddCommandHandler()
        : this(new AipkgPackageReader(), new AipkgPackageArtifactExtractor(), new InstallationStateStore(), new SourceConfigurationStore(), new PackageIndexReader())
    {
    }

    public AddCommandHandler(
        AipkgPackageReader packageReader,
        AipkgPackageArtifactExtractor artifactExtractor,
        InstallationStateStore stateStore,
        SourceConfigurationStore sourceStore,
        PackageIndexReader indexReader)
    {
        ArgumentNullException.ThrowIfNull(packageReader);
        ArgumentNullException.ThrowIfNull(artifactExtractor);
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(sourceStore);
        ArgumentNullException.ThrowIfNull(indexReader);

        _packageReader = packageReader;
        _artifactExtractor = artifactExtractor;
        _stateStore = stateStore;
        _sourceStore = sourceStore;
        _indexReader = indexReader;
    }

    public int Execute(AddCommandOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var repositoryPath = RepositoryPathResolver.Resolve(options.RepositoryPath, options.RepositoryAlias, _sourceStore);

        if (!Directory.Exists(repositoryPath))
        {
            throw new DirectoryNotFoundException($"Repository directory not found: '{repositoryPath}'.");
        }

        var stateDirectoryPath = Path.Combine(repositoryPath, ".aipkgm");
        if (!Directory.Exists(stateDirectoryPath))
        {
            throw new InvalidOperationException($"Repository is not initialized. Run 'aipkgm init --path {repositoryPath}'.");
        }

        var install = ResolvePackageInstallation(options, repositoryPath);

        try
        {
            var read = _packageReader.Read(install.PackagePath);
            var mappings = ResolveMappings(options.Target, read.Manifest.Artifacts);
            var artifactsById = read.Manifest.Artifacts.ToDictionary(a => a.Id, StringComparer.Ordinal);
            var plans = CreateExtractionPlans(read.PackagePath, repositoryPath, mappings, artifactsById);

            EnsureNoCollision(plans);

            _artifactExtractor.Extract(read.PackagePath, plans);
            SaveState(repositoryPath, read, options.Target, install.RecordedPackagePath, mappings);

            Console.WriteLine($"Installed package '{read.Manifest.Id}' {read.Manifest.Version} for target '{options.Target}'.");
            return 0;
        }
        finally
        {
            install.Dispose();
        }
    }

    private ResolvedPackageInstallation ResolvePackageInstallation(AddCommandOptions options, string repositoryPath)
    {
        if (options.IsLocalPackage)
        {
            var localPackagePath = Path.GetFullPath(options.PackagePath!);
            return new ResolvedPackageInstallation(localPackagePath, localPackagePath, null);
        }

        _sourceStore.EnsureInitialized();
        var configuration = _sourceStore.Read();
        var source = configuration.Sources.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, options.SourceName, StringComparison.OrdinalIgnoreCase));

        if (source is null)
        {
            throw new InvalidOperationException($"Source '{options.SourceName}' is not configured.");
        }

        var packages = _indexReader.ReadPackagesFromSource(repositoryPath, source);
        var candidates = packages
            .Where(package => string.Equals(package.Id, options.PackageId, StringComparison.Ordinal))
            .ToList();

        if (candidates.Count == 0)
        {
            throw new InvalidOperationException($"Package '{options.PackageId}' was not found in source '{source.Name}'.");
        }

        var selected = SelectIndexedPackage(source, options, candidates);

        if (string.IsNullOrWhiteSpace(selected.Path))
        {
            throw new InvalidOperationException($"Package '{selected.Id}' {selected.Version} in source '{source.Name}' does not define a package path.");
        }

        return ResolveIndexedPackage(repositoryPath, source, selected.Path);
    }

    private static IndexedPackage SelectIndexedPackage(PackageSource source, AddCommandOptions options, IReadOnlyList<IndexedPackage> candidates)
    {
        if (!string.IsNullOrWhiteSpace(options.Version))
        {
            var exactMatch = candidates.FirstOrDefault(candidate => string.Equals(candidate.Version, options.Version, StringComparison.Ordinal));
            if (exactMatch is null)
            {
                throw new InvalidOperationException($"Package '{options.PackageId}' version '{options.Version}' was not found in source '{source.Name}'.");
            }

            return exactMatch;
        }

        return candidates
            .OrderByDescending(candidate => candidate.Version, Comparer<string>.Create(PackageVersionComparer.Compare))
            .First();
    }

    private static ResolvedPackageInstallation ResolveIndexedPackage(string repositoryPath, PackageSource source, string packagePath)
    {
        return string.Equals(source.Protocol, SourceProtocol.FileSystem, StringComparison.Ordinal)
            ? ResolveFileSystemPackage(repositoryPath, source, packagePath)
            : ResolveHttpPackage(source, packagePath);
    }

    private static ResolvedPackageInstallation ResolveFileSystemPackage(string repositoryPath, PackageSource source, string packagePath)
    {
        var fullIndexPath = Path.IsPathFullyQualified(source.Index)
            ? Path.GetFullPath(source.Index)
            : Path.GetFullPath(Path.Combine(repositoryPath, source.Index));
        var indexDirectory = Path.GetDirectoryName(fullIndexPath) ?? repositoryPath;
        var fullPackagePath = Path.IsPathFullyQualified(packagePath)
            ? Path.GetFullPath(packagePath)
            : Path.GetFullPath(Path.Combine(indexDirectory, packagePath));

        return new ResolvedPackageInstallation(fullPackagePath, fullPackagePath, null);
    }

    private static ResolvedPackageInstallation ResolveHttpPackage(PackageSource source, string packagePath)
    {
        if (!Uri.TryCreate(source.Index, UriKind.Absolute, out var indexUri)
            || (!string.Equals(indexUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(indexUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"HTTP source index must be an absolute HTTP(S) URL. Value: '{source.Index}'.");
        }

        var packageUri = Uri.TryCreate(packagePath, UriKind.Absolute, out var absolutePackageUri)
            ? absolutePackageUri
            : new Uri(indexUri, packagePath);
        var tempPackagePath = Path.Combine(Path.GetTempPath(), $"aipkgm-{Guid.NewGuid():N}.aipkg");

        using (var httpClient = new HttpClient())
        using (var packageStream = httpClient.GetStreamAsync(packageUri).GetAwaiter().GetResult())
        using (var fileStream = File.Create(tempPackagePath))
        {
            packageStream.CopyTo(fileStream);
        }

        return new ResolvedPackageInstallation(tempPackagePath, packageUri.ToString(), tempPackagePath);
    }

    private IReadOnlyList<AipkgArtifactExtractionItem> CreateExtractionPlans(
        string packagePath,
        string repositoryPath,
        IReadOnlyList<ResolvedInstallMapping> mappings,
        IReadOnlyDictionary<string, ArtifactManifest> artifactsById)
    {
        var plans = new List<AipkgArtifactExtractionItem>();

        foreach (var mapping in mappings)
        {
            if (!artifactsById.TryGetValue(mapping.ArtifactId, out var artifact))
            {
                throw new InvalidOperationException($"Mapped artifact '{mapping.ArtifactId}' is not present in package manifest.");
            }

            var destinationPath = Path.Combine(repositoryPath, mapping.Destination.Replace('/', Path.DirectorySeparatorChar));
            var items = _artifactExtractor.Plan(packagePath, artifact.Path, destinationPath);
            plans.AddRange(items);
        }

        return plans;
    }

    private static IReadOnlyList<ResolvedInstallMapping> ResolveMappings(string target, IReadOnlyList<ArtifactManifest> artifacts)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            throw new InvalidOperationException("Install target is required.");
        }

        var profile = ResolveTargetProfile(target);
        var mappings = new List<ResolvedInstallMapping>();

        foreach (var artifact in artifacts)
        {
            var destination = artifact.Kind switch
            {
                ArtifactKind.Instruction => $"{profile.RootPath}/instructions/{GetLeafPath(artifact.Path)}",
                ArtifactKind.Agent => ResolveAgentDestination(profile, artifact),
                ArtifactKind.Skill => $"{profile.RootPath}/skills/{GetLeafPath(artifact.Path)}",
                ArtifactKind.Prompt => $"{profile.RootPath}/prompts/{GetLeafPath(artifact.Path)}",
                _ => throw new InvalidOperationException($"Unsupported artifact kind '{artifact.Kind}'.")
            };

            mappings.Add(new ResolvedInstallMapping(artifact.Id, destination));
        }

        return mappings;
    }

    private static InstallTargetProfile ResolveTargetProfile(string target)
    {
        if (_targetProfiles.TryGetValue(target, out var profile))
        {
            return profile;
        }

        if (!IsPortableTargetSegment(target))
        {
            throw new InvalidOperationException($"Install target '{target}' is invalid.");
        }

        return new InstallTargetProfile($".ai/{target.ToLowerInvariant()}");
    }

    private static string GetLeafPath(string path)
    {
        var normalized = path.TrimEnd('/');
        var lastSeparator = normalized.LastIndexOf('/');
        var leaf = lastSeparator < 0 ? normalized : normalized[(lastSeparator + 1)..];

        if (string.IsNullOrWhiteSpace(leaf))
        {
            throw new InvalidOperationException($"Artifact path '{path}' is invalid for installation mapping.");
        }

        return leaf;
    }

    private static string ResolveAgentDestination(InstallTargetProfile profile, ArtifactManifest artifact)
    {
        var leaf = GetLeafPath(artifact.Path);
        if (artifact.AgentScope is AgentScope.Global)
        {
            if (!IsSupportedGlobalAgentLeaf(leaf))
            {
                throw new InvalidOperationException($"Agent artifact '{artifact.Id}' declares global scope but uses unsupported file name '{leaf}'.");
            }

            return leaf;
        }

        return $"{profile.RootPath}/agents/{leaf}";
    }

    private static bool IsSupportedGlobalAgentLeaf(string leaf)
    {
        return string.Equals(leaf, "agents.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(leaf, "claude.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(leaf, "gemini.md", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPortableTargetSegment(string value)
    {
        if (value.Contains('/') || value.Contains('\\') || value.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_' or '.')
            {
                continue;
            }

            return false;
        }

        return true;
    }

    private static void EnsureNoCollision(IReadOnlyList<AipkgArtifactExtractionItem> plans)
    {
        var seenDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var plan in plans)
        {
            var destinationPath = Path.GetFullPath(plan.DestinationPath);
            if (!seenDestinations.Add(destinationPath))
            {
                throw new InvalidOperationException($"Install collision detected for destination '{destinationPath}'.");
            }

            if (File.Exists(destinationPath) || Directory.Exists(destinationPath))
            {
                throw new InvalidOperationException($"Install collision detected. Destination already exists: '{destinationPath}'.");
            }
        }
    }

    private void SaveState(string repositoryPath, AipkgPackageReadResult read, string target, string packagePath, IReadOnlyList<ResolvedInstallMapping> mappings)
    {
        var currentState = _stateStore.Read(repositoryPath);
        var artifactsById = read.Manifest.Artifacts.ToDictionary(artifact => artifact.Id, StringComparer.Ordinal);

        var installedFiles = mappings
            .Select(mapping => new InstalledFileState(
                mapping.ArtifactId,
                mapping.Destination,
                artifactsById.TryGetValue(mapping.ArtifactId, out var artifact) ? artifact.Integrity : null))
            .ToList();

        var nextPackages = currentState.Packages
            .Where(p => !(string.Equals(p.PackageId, read.Manifest.Id, StringComparison.Ordinal) && string.Equals(p.Target, target, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        nextPackages.Add(new InstalledPackageState(read.Manifest.Id, read.Manifest.Version, target, packagePath, installedFiles));

        _stateStore.Write(repositoryPath, new InstallationState(nextPackages));
    }

    internal sealed record ResolvedInstallMapping(
        string ArtifactId,
        string Destination);

    internal sealed record InstallTargetProfile(
        string RootPath);

    private sealed class ResolvedPackageInstallation(string packagePath, string recordedPackagePath, string? temporaryFilePath) : IDisposable
    {
        public string PackagePath { get; } = packagePath;

        public string RecordedPackagePath { get; } = recordedPackagePath;

        public void Dispose()
        {
            if (!string.IsNullOrWhiteSpace(temporaryFilePath) && File.Exists(temporaryFilePath))
            {
                File.Delete(temporaryFilePath);
            }
        }
    }
}
