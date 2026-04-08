namespace Aipkgm;

internal static class RepositoryPathResolver
{
    public static string Resolve(string? repositoryPath, string? repositoryAlias, SourceConfigurationStore sourceStore)
    {
        ArgumentNullException.ThrowIfNull(sourceStore);

        if (!string.IsNullOrWhiteSpace(repositoryPath) && !string.IsNullOrWhiteSpace(repositoryAlias))
        {
            throw new ArgumentException("Specify either '--path' or '--repository', not both.");
        }

        if (!string.IsNullOrWhiteSpace(repositoryPath))
        {
            return Path.GetFullPath(repositoryPath);
        }

        if (!string.IsNullOrWhiteSpace(repositoryAlias))
        {
            return sourceStore.ResolveRepository(repositoryAlias);
        }

        return Path.GetFullPath(Directory.GetCurrentDirectory());
    }
}
