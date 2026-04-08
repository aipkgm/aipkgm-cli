using System.Text.Json;

namespace Aipkgm;

internal sealed class SourceCommandHandler
{
    private readonly SourceConfigurationStore _sourceStore;

    public SourceCommandHandler()
        : this(new SourceConfigurationStore())
    {
    }

    public SourceCommandHandler(SourceConfigurationStore sourceStore)
    {
        ArgumentNullException.ThrowIfNull(sourceStore);
        _sourceStore = sourceStore;
    }

    public int List(SourceListOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.EnsureInitialized();

        var configuration = _sourceStore.Read();

        if (string.Equals(options.Format, SourceListFormat.Json, StringComparison.Ordinal))
        {
            Console.WriteLine(JsonSerializer.Serialize(configuration, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        if (configuration.Sources.Count == 0)
        {
            Console.WriteLine("No source configured.");
            return 0;
        }

        for (var i = 0; i < configuration.Sources.Count; i++)
        {
            var source = configuration.Sources[i];
            Console.WriteLine($"{i + 1}. {source.Name} {source.Protocol} {source.Index}");
        }

        return 0;
    }

    public int Add(SourceAddOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.EnsureInitialized();

        var configuration = _sourceStore.Read();
        var name = options.Name.Trim();
        var protocol = NormalizeProtocol(options.Protocol);
        var index = options.Index.Trim();

        var nameExists = configuration.Sources.Any(source => string.Equals(source.Name, name, StringComparison.OrdinalIgnoreCase));
        if (nameExists)
        {
            throw new InvalidOperationException($"Source name already exists: {name}");
        }

        var exists = configuration.Sources.Any(source =>
            string.Equals(source.Protocol, protocol, StringComparison.Ordinal)
            && string.Equals(source.Index, index, StringComparison.Ordinal));

        if (exists)
        {
            throw new InvalidOperationException($"Source already exists: {protocol} {index}");
        }

        var nextSources = configuration.Sources
            .Append(new PackageSource(name, protocol, index))
            .ToList();

        _sourceStore.Write(new SourceConfiguration(nextSources));

        Console.WriteLine($"Source added: {name} {protocol} {index}");
        return 0;
    }

    public int Remove(SourceRemoveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        _sourceStore.EnsureInitialized();

        var configuration = _sourceStore.Read();
        var name = options.Name.Trim();

        var nextSources = configuration.Sources
            .Where(source => !string.Equals(source.Name, name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (nextSources.Count == configuration.Sources.Count)
        {
            throw new InvalidOperationException($"Source not found: {name}");
        }

        _sourceStore.Write(new SourceConfiguration(nextSources));

        Console.WriteLine($"Source removed: {name}");
        return 0;
    }

    private static string NormalizeProtocol(string protocol)
    {
        if (string.IsNullOrWhiteSpace(protocol))
        {
            throw new ArgumentException("Protocol is required.", nameof(protocol));
        }

        return protocol.Trim().ToLowerInvariant();
    }
}
