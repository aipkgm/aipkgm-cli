using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class RepositoryCommandHandler
{
    private const string StateDirectoryName = ".aipkgm";

    private readonly SourceConfigurationStore _sourceStore;

    public RepositoryCommandHandler()
        : this(new SourceConfigurationStore())
    {
    }

    public RepositoryCommandHandler(SourceConfigurationStore sourceStore)
    {
        ArgumentNullException.ThrowIfNull(sourceStore);
        _sourceStore = sourceStore;
    }

    public int List(RepositoryListOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var repositories = _sourceStore.ListRepositories();

        if (string.Equals(options.Format, RepositoryListFormat.Json, StringComparison.Ordinal))
        {
            Console.WriteLine(JsonSerializer.Serialize(new RepositoryListResult(repositories), RepositoryCommandJsonSerializerOptions.Value));
            return 0;
        }

        if (repositories.Count == 0)
        {
            Console.WriteLine("No repository configured.");
            return 0;
        }

        for (var i = 0; i < repositories.Count; i++)
        {
            var repository = repositories[i];
            Console.WriteLine($"{i + 1}. {repository.Name} {repository.Path}");
        }

        return 0;
    }

    public int Init(RepositoryInitOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.RepositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(options));
        }

        var repositoryPath = Path.GetFullPath(options.RepositoryPath);
        if (!Directory.Exists(repositoryPath))
        {
            throw new DirectoryNotFoundException($"Repository directory not found: '{repositoryPath}'.");
        }

        var stateDirectoryPath = Path.Combine(repositoryPath, StateDirectoryName);
        var created = false;
        if (Directory.Exists(stateDirectoryPath))
        {
            Console.WriteLine($"Already initialized: {stateDirectoryPath}");
        }

        if (!Directory.Exists(stateDirectoryPath))
        {
            var directoryInfo = Directory.CreateDirectory(stateDirectoryPath);
            directoryInfo.Attributes |= FileAttributes.Hidden;
            created = true;
        }

        if (created)
        {
            Console.WriteLine($"Initialized repository: {stateDirectoryPath}");
        }

        if (!string.IsNullOrWhiteSpace(options.RepositoryAlias))
        {
            _sourceStore.SetRepository(options.RepositoryAlias, repositoryPath);
            Console.WriteLine($"Registered repository alias '{options.RepositoryAlias}' -> '{repositoryPath}'.");
        }

        return 0;
    }

    public int Add(RepositoryAddOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.AddRepository(options.Name, options.Path);
        Console.WriteLine($"Repository added: {options.Name} {Path.GetFullPath(options.Path)}");
        return 0;
    }

    public int Update(RepositoryUpdateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.UpdateRepository(options.Name, options.Path);
        Console.WriteLine($"Repository updated: {options.Name} {Path.GetFullPath(options.Path)}");
        return 0;
    }

    public int Remove(RepositoryRemoveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.RemoveRepository(options.Name);
        Console.WriteLine($"Repository removed: {options.Name}");
        return 0;
    }
}

internal sealed record RepositoryListResult(
    [property: JsonPropertyName("repositories")] IReadOnlyList<ConfiguredRepository> Repositories);

internal static class RepositoryCommandJsonSerializerOptions
{
    public static readonly JsonSerializerOptions Value = new()
    {
        WriteIndented = true
    };
}
