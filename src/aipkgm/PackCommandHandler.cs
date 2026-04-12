using Aipkgm.Manifest;
using Aipkgm.Packaging;

namespace Aipkgm;

internal sealed class PackCommandHandler
{
    private readonly AipkgPackageWriter _packageWriter;
    private readonly BundleDefinitionFileReader _bundleDefinitionReader;

    public PackCommandHandler()
        : this(new AipkgPackageWriter(), new BundleDefinitionFileReader())
    {
    }

    public PackCommandHandler(
        AipkgPackageWriter packageWriter,
        BundleDefinitionFileReader bundleDefinitionReader)
    {
        ArgumentNullException.ThrowIfNull(packageWriter);
        ArgumentNullException.ThrowIfNull(bundleDefinitionReader);

        _packageWriter = packageWriter;
        _bundleDefinitionReader = bundleDefinitionReader;
    }

    public int Execute(PackOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var bundlePath = Path.GetFullPath(options.BundlePath);
        var definition = _bundleDefinitionReader.Read(bundlePath);
        var bundleDirectory = Path.GetDirectoryName(bundlePath) ?? throw new InvalidOperationException("Bundle definition directory cannot be resolved.");

        var sourceDirectory = definition.Discover.Source;

        var outputPath = ResolveOutputPath(bundlePath, bundleDirectory, options.OutputPackagePath, definition.OutputPackagePath);
        var artifacts = BuildArtifactsFromBundle(definition.Artifacts);
        if (artifacts.Count == 0)
        {
            throw new InvalidOperationException("No artifacts found in the bundle definition.");
        }

        var metadata = definition.Manifest;
        var manifest = new PackageManifest(
            "1.0",
            metadata.Id,
            metadata.Version,
            metadata.Name,
            metadata.Description,
            metadata.Publisher,
            metadata.Authors,
            metadata.License,
            metadata.Homepage,
            metadata.Repository,
            metadata.Documentation,
            metadata.MinClientVersion,
            metadata.Tags,
            metadata.Dependencies,
            artifacts);

        _packageWriter.Write(sourceDirectory, manifest, outputPath);

        Console.WriteLine($"Package created: {outputPath} ({artifacts.Count} artifact(s))");
        return 0;
    }

    private static string ResolveOutputPath(string bundlePath, string bundleDirectory, string? commandOutputPath, string? definitionOutputPath)
    {
        if (!string.IsNullOrWhiteSpace(commandOutputPath))
        {
            return Path.GetFullPath(commandOutputPath);
        }

        if (!string.IsNullOrWhiteSpace(definitionOutputPath))
        {
            return ResolvePath(bundleDirectory, definitionOutputPath);
        }

        var bundleFileName = Path.GetFileName(bundlePath);
        var packageFileName = bundleFileName.EndsWith(".bundle.json", StringComparison.OrdinalIgnoreCase)
            ? $"{bundleFileName[..^".bundle.json".Length]}.aipkg"
            : $"{Path.GetFileNameWithoutExtension(bundleFileName)}.aipkg";

        return Path.Combine(bundleDirectory, packageFileName);
    }

    private static string ResolvePath(string baseDirectory, string path)
    {
        return Path.IsPathFullyQualified(path)
            ? Path.GetFullPath(path)
            : Path.GetFullPath(Path.Combine(baseDirectory, path));
    }

    private static List<ArtifactManifest> BuildArtifactsFromBundle(IReadOnlyList<BundleArtifactDefinition> bundleArtifacts)
    {
        var metadataInference = new ArtifactMetadataInference();

        return bundleArtifacts
            .Select(artifact =>
            {
                var inferred = metadataInference.Infer(artifact.Path, artifact.Kind);

                return new ArtifactManifest(
                    artifact.Id,
                    artifact.Kind,
                    artifact.Path,
                    InstructionScope: artifact.InstructionScope ?? inferred.InstructionScope,
                    AgentScope: artifact.AgentScope ?? inferred.AgentScope,
                    AgentRole: artifact.AgentRole,
                    AppliesTo: artifact.AppliesTo);
            })
            .ToList();
    }
}
