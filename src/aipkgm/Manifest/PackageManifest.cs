namespace Aipkgm.Manifest;

public sealed record PackageManifest(
    string SchemaVersion,
    string Id,
    string Version,
    string Name,
    string? Description,
    string? Publisher,
    IReadOnlyList<string> Authors,
    string? License,
    string? Homepage,
    string? Repository,
    string? Documentation,
    string? MinClientVersion,
    IReadOnlyList<string> Tags,
    IReadOnlyList<PackageDependencyManifest> Dependencies,
    IReadOnlyList<ArtifactManifest> Artifacts);
