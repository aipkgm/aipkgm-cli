using Aipkgm.Packaging;

namespace Aipkgm;

internal sealed class RemoveCommandHandler
{
    private readonly InstallationStateStore _stateStore;

    public RemoveCommandHandler()
        : this(new InstallationStateStore())
    {
    }

    public RemoveCommandHandler(InstallationStateStore stateStore)
    {
        ArgumentNullException.ThrowIfNull(stateStore);

        _stateStore = stateStore;
    }

    public int Execute(RemoveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.PackageId))
        {
            throw new ArgumentException("Package id is required.", nameof(options));
        }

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
        var installedPackage = ResolveInstalledPackage(state, options);
        var trackedItems = CreateTrackedItems(repositoryPath, installedPackage);

        ValidateTrackedItems(trackedItems, options.Force);
        DeleteTrackedItems(trackedItems, repositoryPath);
        SaveState(repositoryPath, state, installedPackage);

        Console.WriteLine($"Removed package '{installedPackage.PackageId}' {installedPackage.PackageVersion} from target '{installedPackage.Target}'.");
        return 0;
    }

    private static InstalledPackageState ResolveInstalledPackage(InstallationState state, RemoveOptions options)
    {
        var candidates = state.Packages
            .Where(package => string.Equals(package.PackageId, options.PackageId, StringComparison.Ordinal))
            .ToList();

        if (!string.IsNullOrWhiteSpace(options.Target))
        {
            var normalizedTarget = InstallTargetResolver.Normalize(options.Target);
            candidates = candidates
                .Where(package => InstallTargetResolver.AreEquivalent(package.Target, normalizedTarget))
                .ToList();
        }

        return candidates.Count switch
        {
            0 when string.IsNullOrWhiteSpace(options.Target) => throw new InvalidOperationException($"Package '{options.PackageId}' is not installed."),
            0 => throw new InvalidOperationException($"Package '{options.PackageId}' is not installed for target '{options.Target}'."),
            > 1 => throw new InvalidOperationException($"Package '{options.PackageId}' is installed for multiple targets. Specify '--target'."),
            _ => candidates[0]
        };
    }

    private static IReadOnlyList<TrackedInstallItem> CreateTrackedItems(string repositoryPath, InstalledPackageState installedPackage)
    {
        return installedPackage.Files
            .Select(file => CreateTrackedItem(repositoryPath, file))
            .OrderByDescending(item => item.FullPath.Length)
            .ToList();
    }

    private static TrackedInstallItem CreateTrackedItem(string repositoryPath, InstalledFileState file)
    {
        var fullPath = GetTrackedFullPath(repositoryPath, file.Destination);

        if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
        {
            return new TrackedInstallItem(file, fullPath, TrackedItemState.Missing);
        }

        if (string.IsNullOrWhiteSpace(file.Integrity))
        {
            return new TrackedInstallItem(file, fullPath, TrackedItemState.Unknown);
        }

        return ArtifactIntegrityCalculator.TryComputeForPath(fullPath, out var currentIntegrity)
            && string.Equals(currentIntegrity, file.Integrity, StringComparison.Ordinal)
            ? new TrackedInstallItem(file, fullPath, TrackedItemState.Original)
            : new TrackedInstallItem(file, fullPath, TrackedItemState.Modified);
    }

    private static void ValidateTrackedItems(IReadOnlyList<TrackedInstallItem> trackedItems, bool force)
    {
        if (force)
        {
            return;
        }

        var blockedDestinations = trackedItems
            .Where(item => item.State is TrackedItemState.Modified or TrackedItemState.Unknown)
            .Select(item => $"'{item.File.Destination}'")
            .ToList();

        if (blockedDestinations.Count == 0)
        {
            return;
        }

        throw new InvalidOperationException($"Tracked content was modified for {string.Join(", ", blockedDestinations)}. Re-run with '--force' to remove anyway.");
    }

    private static void DeleteTrackedItems(IReadOnlyList<TrackedInstallItem> trackedItems, string repositoryPath)
    {
        foreach (var trackedItem in trackedItems)
        {
            if (File.Exists(trackedItem.FullPath))
            {
                File.Delete(trackedItem.FullPath);
                DeleteEmptyParentDirectories(Path.GetDirectoryName(trackedItem.FullPath), repositoryPath);
                continue;
            }

            if (!Directory.Exists(trackedItem.FullPath))
            {
                continue;
            }

            Directory.Delete(trackedItem.FullPath, recursive: true);
            DeleteEmptyParentDirectories(Path.GetDirectoryName(trackedItem.FullPath), repositoryPath);
        }
    }

    private void SaveState(string repositoryPath, InstallationState currentState, InstalledPackageState removedPackage)
    {
        var nextPackages = currentState.Packages.ToList();
        nextPackages.Remove(removedPackage);
        _stateStore.Write(repositoryPath, new InstallationState(nextPackages));
    }

    private static string GetTrackedFullPath(string repositoryPath, string destination)
    {
        var fullPath = Path.GetFullPath(Path.Combine(repositoryPath, destination.Replace('/', Path.DirectorySeparatorChar)));
        if (!IsPathWithinRepository(repositoryPath, fullPath))
        {
            throw new InvalidOperationException($"Tracked path '{destination}' resolves outside the repository.");
        }

        return fullPath;
    }

    private static void DeleteEmptyParentDirectories(string? directoryPath, string repositoryPath)
    {
        var normalizedRepositoryPath = Path.GetFullPath(repositoryPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var currentPath = directoryPath;

        while (!string.IsNullOrWhiteSpace(currentPath))
        {
            var fullCurrentPath = Path.GetFullPath(currentPath);
            if (string.Equals(fullCurrentPath, normalizedRepositoryPath, StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (!IsPathWithinRepository(normalizedRepositoryPath, fullCurrentPath) || !Directory.Exists(fullCurrentPath))
            {
                break;
            }

            if (Directory.EnumerateFileSystemEntries(fullCurrentPath).Any())
            {
                break;
            }

            Directory.Delete(fullCurrentPath);
            currentPath = Path.GetDirectoryName(fullCurrentPath);
        }
    }

    private static bool IsPathWithinRepository(string repositoryPath, string candidatePath)
    {
        var normalizedRepositoryPath = Path.GetFullPath(repositoryPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var normalizedCandidatePath = Path.GetFullPath(candidatePath);

        return string.Equals(normalizedCandidatePath, normalizedRepositoryPath, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidatePath.StartsWith(normalizedRepositoryPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidatePath.StartsWith(normalizedRepositoryPath + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private sealed record TrackedInstallItem(
        InstalledFileState File,
        string FullPath,
        TrackedItemState State);

    private enum TrackedItemState
    {
        Original,
        Modified,
        Missing,
        Unknown
    }
}
