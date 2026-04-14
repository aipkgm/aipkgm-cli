namespace Aipkgm;

internal sealed class UpdateCommandHandler
{
    private readonly InstallationStateStore _stateStore;
    private readonly SourceConfigurationStore _sourceStore;
    private readonly PackageIndexReader _indexReader;

    public UpdateCommandHandler()
        : this(new InstallationStateStore(), new SourceConfigurationStore(), new PackageIndexReader())
    {
    }

    public UpdateCommandHandler(InstallationStateStore stateStore, SourceConfigurationStore sourceStore, PackageIndexReader indexReader)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(sourceStore);
        ArgumentNullException.ThrowIfNull(indexReader);

        _stateStore = stateStore;
        _sourceStore = sourceStore;
        _indexReader = indexReader;
    }

    public int Execute(UpdateOptions options)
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
            throw new InvalidOperationException($"Repository is not initialized. Run 'aipkgm repository init --path {repositoryPath}'.");
        }

        _sourceStore.EnsureInitialized();
        var sources = _sourceStore.Read();
        var state = _stateStore.Read(repositoryPath);
        var indexedPackages = _indexReader.ReadPackages(repositoryPath, sources);

        var latestByPackageId = new Dictionary<string, IndexedPackage>(StringComparer.Ordinal);
        foreach (var indexedPackage in indexedPackages)
        {
            if (!latestByPackageId.TryGetValue(indexedPackage.Id, out var existing)
                || PackageVersionComparer.Compare(indexedPackage.Version, existing.Version) > 0)
            {
                latestByPackageId[indexedPackage.Id] = indexedPackage;
            }
        }

        var availableUpdates = state.Packages
            .Where(installed => latestByPackageId.TryGetValue(installed.PackageId, out var latest)
                && PackageVersionComparer.Compare(latest.Version, installed.PackageVersion) > 0)
            .ToList();

        Console.WriteLine($"Update scan completed: {state.Packages.Count} installed package(s), {sources.Sources.Count} source(s), {availableUpdates.Count} update(s) available.");
        return 0;
    }
}
