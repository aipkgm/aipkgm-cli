namespace Aipkgm;

internal static class SourceCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm source <list|add|remove|rm> [options]
        Sub-commands:
          list    List configured package sources.
          add     Add a package source.
          remove  Remove a package source.
          rm      Alias for remove.
        """;

    private static readonly string _listUsage =
        """
        Usage: aipkgm source list [--format <text|json>]
        Options:
          --format  Output format. Defaults to 'text'.
        """;

    private static readonly string _addUsage =
        """
        Usage: aipkgm source add --name <name> --protocol <http|filesystem> --index <value>
        Options:
          --name      Source name.
          --protocol  Source protocol ('http' or 'filesystem').
          --index     Source index location.
        """;

    private static readonly string _removeUsage =
        """
        Usage: aipkgm source remove --name <name>
        Options:
          --name      Source name to remove.
        """;

    public static string Name => "source";

    public static string Description => "Manage package sources.";

    public static int Execute(string[] args)
    {
        if (args.Length == 0 || CommandRunner.IsHelpRequested(args))
        {
            Console.WriteLine(_usage);
            return args.Length == 0 ? 1 : 0;
        }

        var subCommand = args[0];
        var subCommandArgs = args.Length > 1 ? args[1..] : [];

        return subCommand switch
        {
            "list" => ExecuteList(subCommandArgs),
            "add" => ExecuteAdd(subCommandArgs),
            "remove" => ExecuteRemove(subCommandArgs),
            "rm" => ExecuteRemove(subCommandArgs),
            _ => ExecuteUnknown(subCommand)
        };
    }

    private static int ExecuteList(string[] args)
    {
        return CommandRunner.Execute<SourceListOptions>(
            args,
            _listUsage,
            TryParseList,
            static options => new SourceCommandHandler().List(options));
    }

    private static int ExecuteAdd(string[] args)
    {
        return CommandRunner.Execute<SourceAddOptions>(
            args,
            _addUsage,
            TryParseAdd,
            static options => new SourceCommandHandler().Add(options));
    }

    private static int ExecuteRemove(string[] args)
    {
        return CommandRunner.Execute<SourceRemoveOptions>(
            args,
            _removeUsage,
            TryParseRemove,
            static options => new SourceCommandHandler().Remove(options));
    }

    private static int ExecuteUnknown(string subCommand)
    {
        Console.Error.WriteLine($"Unknown sub-command '{subCommand}'.");
        Console.WriteLine(_usage);
        return 1;
    }

    private static bool TryParseList(string[] args, out SourceListOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        var format = SourceListFormat.Text;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{argument}'.";
                return false;
            }

            if (i + 1 >= args.Length)
            {
                error = $"Missing value for option '{argument}'.";
                return false;
            }

            var value = args[++i];

            switch (argument)
            {
                case "--format":
                    format = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (!string.Equals(format, SourceListFormat.Text, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(format, SourceListFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            error = "Option '--format' supports only 'text' or 'json'.";
            return false;
        }

        options = new SourceListOptions(format.ToLowerInvariant());
        return true;
    }

    private static bool TryParseAdd(string[] args, out SourceAddOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? name = null;
        string? protocol = null;
        string? index = null;

        if (!TryParseOptions(args, out var parsed, out error))
        {
            return false;
        }

        foreach (var pair in parsed)
        {
            switch (pair.Option)
            {
                case "--name":
                    name = pair.Value;
                    break;
                case "--protocol":
                    protocol = pair.Value;
                    break;
                case "--index":
                    index = pair.Value;
                    break;
                default:
                    error = $"Unknown option '{pair.Option}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Option '--name' is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(protocol))
        {
            error = "Option '--protocol' is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(index))
        {
            error = "Option '--index' is required.";
            return false;
        }

        options = new SourceAddOptions(name, protocol, index);
        return true;
    }

    private static bool TryParseRemove(string[] args, out SourceRemoveOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? name = null;

        if (!TryParseOptions(args, out var parsed, out error))
        {
            return false;
        }

        foreach (var pair in parsed)
        {
            switch (pair.Option)
            {
                case "--name":
                    name = pair.Value;
                    break;
                default:
                    error = $"Unknown option '{pair.Option}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Option '--name' is required.";
            return false;
        }

        options = new SourceRemoveOptions(name);
        return true;
    }

    private static bool TryParseOptions(string[] args, out List<OptionValue> result, out string error)
    {
        result = [];
        error = string.Empty;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{argument}'.";
                return false;
            }

            if (i + 1 >= args.Length)
            {
                error = $"Missing value for option '{argument}'.";
                return false;
            }

            var value = args[++i];
            result.Add(new OptionValue(argument, value));
        }

        return true;
    }

    private sealed record OptionValue(string Option, string Value);
}

internal static class SourceListFormat
{
    public const string Text = "text";
    public const string Json = "json";
}

internal sealed record SourceListOptions(string Format);

internal sealed record SourceAddOptions(string Name, string Protocol, string Index);

internal sealed record SourceRemoveOptions(string Name);
