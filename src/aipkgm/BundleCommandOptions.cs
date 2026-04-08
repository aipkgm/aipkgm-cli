namespace Aipkgm;

internal sealed record BundleCommandOptions(
    string DiscoverPath,
    string? OutputPath,
    string Id,
    string Version,
    string Name,
    bool InferMetadata);
