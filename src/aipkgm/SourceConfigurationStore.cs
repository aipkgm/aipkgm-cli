using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm;

internal sealed class SourceConfigurationStore
{
    private const string ConfigFileName = "aipkgm.config.json";

    private static readonly PackageSource _defaultSource = new(
        "default",
        SourceProtocol.Http,
        "https://github.com/aipkgm/registry/aipkgm.index.json");

    private static readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly string _configFilePath;

    /// <summary>
    /// Creates a store that reads from <c>aipkgm.config.json</c> next to the running executable.
    /// </summary>
    public SourceConfigurationStore()
        : this(AppContext.BaseDirectory)
    {
    }

    /// <summary>
    /// Creates a store that reads from <c>aipkgm.config.json</c> inside the specified directory.
    /// </summary>
    public SourceConfigurationStore(string configDirectoryPath)
    {
        if (string.IsNullOrWhiteSpace(configDirectoryPath))
        {
            throw new ArgumentException("Config directory path is required.", nameof(configDirectoryPath));
        }

        _configFilePath = Path.Combine(Path.GetFullPath(configDirectoryPath), ConfigFileName);
    }

    public SourceConfiguration Read()
    {
        if (!File.Exists(_configFilePath))
        {
            return new SourceConfiguration([], []);
        }

        using var stream = File.OpenRead(_configFilePath);
        var state = JsonSerializer.Deserialize<SourceConfiguration>(stream, _serializerOptions);
        var configuration = state is null
            ? new SourceConfiguration([], [])
            : new SourceConfiguration(state.Sources ?? [], state.RepositoryAliases ?? []);
        Validate(configuration);
        return configuration;
    }

    public void Write(SourceConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        Validate(configuration);
        var sources = configuration.Sources ?? [];
        var repositoryAliases = configuration.RepositoryAliases ?? [];

        var configDirectory = Path.GetDirectoryName(_configFilePath);
        if (!string.IsNullOrWhiteSpace(configDirectory))
        {
            Directory.CreateDirectory(configDirectory);
        }

        var normalized = new SourceConfiguration(
            sources
                .OrderBy(source => source.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(source => source.Protocol, StringComparer.Ordinal)
                .ThenBy(source => source.Index, StringComparer.Ordinal)
                .ToList(),
            repositoryAliases.Count == 0
                ? null
                : repositoryAliases
                    .OrderBy(repository => repository.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(repository => repository with { Path = Path.GetFullPath(repository.Path) })
                    .ToList());

        using var stream = File.Create(_configFilePath);
        JsonSerializer.Serialize(stream, normalized, _serializerOptions);
    }

    public void SetRepository(string name, string repositoryPath)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Repository alias is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        var configuration = Read();
        var normalizedName = name.Trim();
        var normalizedPath = Path.GetFullPath(repositoryPath);
        Write(configuration with { RepositoryAliases = UpsertRepository(configuration.RepositoryAliases, normalizedName, normalizedPath, requireExisting: false) });
    }

    public IReadOnlyList<ConfiguredRepository> ListRepositories()
    {
        var configuration = Read();
        return configuration.RepositoryAliases;
    }

    public void AddRepository(string name, string repositoryPath)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Repository alias is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        var configuration = Read();
        var normalizedName = name.Trim();
        var normalizedPath = Path.GetFullPath(repositoryPath);

        if (configuration.RepositoryAliases.Any(repository => string.Equals(repository.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Repository alias already exists: {normalizedName}");
        }

        Write(configuration with { RepositoryAliases = UpsertRepository(configuration.RepositoryAliases, normalizedName, normalizedPath, requireExisting: false) });
    }

    public void UpdateRepository(string name, string repositoryPath)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Repository alias is required.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            throw new ArgumentException("Repository path is required.", nameof(repositoryPath));
        }

        var configuration = Read();
        var normalizedName = name.Trim();
        var normalizedPath = Path.GetFullPath(repositoryPath);

        Write(configuration with { RepositoryAliases = UpsertRepository(configuration.RepositoryAliases, normalizedName, normalizedPath, requireExisting: true) });
    }

    public void RemoveRepository(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Repository alias is required.", nameof(name));
        }

        var configuration = Read();
        var normalizedName = name.Trim();
        var repositories = configuration.RepositoryAliases
            .Where(repository => !string.Equals(repository.Name, normalizedName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (repositories.Count == configuration.RepositoryAliases.Count)
        {
            throw new InvalidOperationException($"Repository alias not found: {normalizedName}");
        }

        Write(configuration with { RepositoryAliases = repositories });
    }

    public string ResolveRepository(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Repository alias is required.", nameof(name));
        }

        var configuration = Read();
        var repository = configuration.RepositoryAliases.FirstOrDefault(candidate =>
            string.Equals(candidate.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

        if (repository is null)
        {
            throw new InvalidOperationException($"Repository alias '{name}' is not configured.");
        }

        return Path.GetFullPath(repository.Path);
    }

    /// <summary>
    /// Ensures the config file exists. Creates it with the default source if missing.
    /// </summary>
    public void EnsureInitialized()
    {
        if (!File.Exists(_configFilePath))
        {
            Write(new SourceConfiguration([_defaultSource]));
        }
    }

    private static void Validate(SourceConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var sources = configuration.Sources ?? [];
        var repositoryAliases = configuration.RepositoryAliases ?? [];

        var sourceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];

            if (string.IsNullOrWhiteSpace(source.Name))
            {
                throw new InvalidOperationException($"Source at index {i} must define a non-empty name.");
            }

            if (!IsValidSourceName(source.Name))
            {
                throw new InvalidOperationException($"Source '{source.Name}' has invalid name. Supported characters: letters, digits, '-', '_' and '.'.");
            }

            if (!sourceNames.Add(source.Name))
            {
                throw new InvalidOperationException($"Source name '{source.Name}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(source.Protocol))
            {
                throw new InvalidOperationException($"Source at index {i} must define a non-empty protocol.");
            }

            if (string.IsNullOrWhiteSpace(source.Index))
            {
                throw new InvalidOperationException($"Source at index {i} must define a non-empty index.");
            }

            if (!IsSupportedProtocol(source.Protocol))
            {
                throw new InvalidOperationException($"Source at index {i} has unsupported protocol '{source.Protocol}'. Supported values: 'http', 'filesystem'.");
            }
        }

        var repositoryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < repositoryAliases.Count; i++)
        {
            var repository = repositoryAliases[i];

            if (string.IsNullOrWhiteSpace(repository.Name))
            {
                throw new InvalidOperationException($"Repository at index {i} must define a non-empty name.");
            }

            if (!IsValidConfiguredName(repository.Name))
            {
                throw new InvalidOperationException($"Repository alias '{repository.Name}' has invalid name. Supported characters: letters, digits, '-', '_' and '.'.");
            }

            if (!repositoryNames.Add(repository.Name))
            {
                throw new InvalidOperationException($"Repository alias '{repository.Name}' is duplicated.");
            }

            if (string.IsNullOrWhiteSpace(repository.Path))
            {
                throw new InvalidOperationException($"Repository alias '{repository.Name}' must define a non-empty path.");
            }
        }
    }

    private static bool IsSupportedProtocol(string protocol)
    {
        return string.Equals(protocol, SourceProtocol.Http, StringComparison.Ordinal)
            || string.Equals(protocol, SourceProtocol.FileSystem, StringComparison.Ordinal);
    }

    private static IReadOnlyList<ConfiguredRepository> UpsertRepository(
        IReadOnlyList<ConfiguredRepository>? repositories,
        string name,
        string repositoryPath,
        bool requireExisting)
    {
        var existingRepositories = repositories ?? [];
        var exists = existingRepositories.Any(repository => string.Equals(repository.Name, name, StringComparison.OrdinalIgnoreCase));

        if (requireExisting && !exists)
        {
            throw new InvalidOperationException($"Repository alias not found: {name}");
        }

        return existingRepositories
            .Where(repository => !string.Equals(repository.Name, name, StringComparison.OrdinalIgnoreCase))
            .Append(new ConfiguredRepository(name, repositoryPath))
            .ToList();
    }

    private static bool IsValidSourceName(string value)
    {
        return IsValidConfiguredName(value);
    }

    private static bool IsValidConfiguredName(string value)
    {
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
}

internal static class SourceProtocol
{
    public const string Http = "http";
    public const string FileSystem = "filesystem";
}

internal sealed record SourceConfiguration(
    [property: JsonPropertyName("sources")] IReadOnlyList<PackageSource> Sources,
    [property: JsonPropertyName("repositories")] IReadOnlyList<ConfiguredRepository>? RepositoryAliases = null);

internal sealed record PackageSource(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("protocol")] string Protocol,
    [property: JsonPropertyName("index")] string Index);

internal sealed record ConfiguredRepository(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("path")] string Path);
