namespace Aipkgm;

internal sealed record AddCommandOptions(
    string? PackagePath,
    string? PackageId,
    string? SourceName,
    string? Version,
    string? RepositoryPath,
    string? RepositoryAlias,
    string Target)
{
    public bool IsLocalPackage => !string.IsNullOrWhiteSpace(PackagePath);
}
