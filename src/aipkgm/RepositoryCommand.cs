namespace Aipkgm;

internal static class RepositoryCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm repository <init|list|add|update|remove|rm> [options]
        Sub-commands:
          init    Initialize a repository for AI package consumption.
          list    List registered repositories.
          add     Add a repository alias.
          update  Update a repository alias.
          remove  Remove a repository alias.
          rm      Alias for remove.
        """;

    private static readonly string _initUsage =
        """
        Usage: aipkgm repository init [--path <directory>] [--register-as <name>]
        Options:
          --path, -p         Repository path to initialize. Defaults to current directory.
          --register-as, -r  Register the repository path under a reusable alias.
        """;

    private static readonly string _listUsage =
        """
        Usage: aipkgm repository list [--format <text|json>]
        Options:
          --format  Output format. Defaults to 'text'.
        """;

    private static readonly string _addUsage =
        """
        Usage: aipkgm repository add --name <name> --path <directory>
        Options:
          --name  Repository alias.
          --path  Repository path.
        """;

    private static readonly string _updateUsage =
        """
        Usage: aipkgm repository update --name <name> --path <directory>
        Options:
          --name  Repository alias.
          --path  Repository path.
        """;

    private static readonly string _removeUsage =
        """
        Usage: aipkgm repository remove --name <name>
        Options:
          --name  Repository alias to remove.
        """;

    public static string Name => "repository";

    public static string Description => "Manage registered repositories.";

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
            "init" => ExecuteInit(subCommandArgs),
            "list" => ExecuteList(subCommandArgs),
            "add" => ExecuteAdd(subCommandArgs),
            "update" => ExecuteUpdate(subCommandArgs),
            "remove" => ExecuteRemove(subCommandArgs),
            "rm" => ExecuteRemove(subCommandArgs),
            _ => ExecuteUnknown(subCommand)
        };
    }

    private static int ExecuteInit(string[] args)
    {
        return CommandRunner.Execute<RepositoryInitOptions>(
            args,
            _initUsage,
            TryParseInit,
            static options => new RepositoryCommandHandler().Init(options),
            static ex => ex is IOException or UnauthorizedAccessException or ArgumentException);
    }

    private static int ExecuteList(string[] args)
    {
        return CommandRunner.Execute<RepositoryListOptions>(
            args,
            _listUsage,
            TryParseList,
            static options => new RepositoryCommandHandler().List(options));
    }

    private static int ExecuteAdd(string[] args)
    {
        return CommandRunner.Execute<RepositoryAddOptions>(
            args,
            _addUsage,
            TryParseAdd,
            static options => new RepositoryCommandHandler().Add(options));
    }

    private static int ExecuteUpdate(string[] args)
    {
        return CommandRunner.Execute<RepositoryUpdateOptions>(
            args,
            _updateUsage,
            TryParseUpdate,
            static options => new RepositoryCommandHandler().Update(options));
    }

    private static int ExecuteRemove(string[] args)
    {
        return CommandRunner.Execute<RepositoryRemoveOptions>(
            args,
            _removeUsage,
            TryParseRemove,
            static options => new RepositoryCommandHandler().Remove(options));
    }

    private static int ExecuteUnknown(string subCommand)
    {
        Console.Error.WriteLine($"Unknown sub-command '{subCommand}'.");
        Console.WriteLine(_usage);
        return 1;
    }

    private static bool TryParseList(string[] args, out RepositoryListOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        var format = RepositoryListFormat.Text;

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

        if (!string.Equals(format, RepositoryListFormat.Text, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(format, RepositoryListFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            error = "Option '--format' supports only 'text' or 'json'.";
            return false;
        }

        options = new RepositoryListOptions(format.ToLowerInvariant());
        return true;
    }

    private static bool TryParseInit(string[] args, out RepositoryInitOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? repositoryPath = null;
        string? repositoryAlias = null;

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
                case "--path":
                case "-p":
                    repositoryPath = value;
                    break;
                case "--register-as":
                case "-r":
                    repositoryAlias = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (repositoryAlias is not null && string.IsNullOrWhiteSpace(repositoryAlias))
        {
            error = "Option '--register-as' cannot be empty.";
            return false;
        }

        repositoryPath ??= Directory.GetCurrentDirectory();
        options = new RepositoryInitOptions(repositoryPath, repositoryAlias);
        return true;
    }

    private static bool TryParseAdd(string[] args, out RepositoryAddOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        if (!TryParseUpsert(args, out var name, out var path, out error))
        {
            return false;
        }

        options = new RepositoryAddOptions(name!, path!);
        return true;
    }

    private static bool TryParseUpdate(string[] args, out RepositoryUpdateOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        if (!TryParseUpsert(args, out var name, out var path, out error))
        {
            return false;
        }

        options = new RepositoryUpdateOptions(name!, path!);
        return true;
    }

    private static bool TryParseRemove(string[] args, out RepositoryRemoveOptions? options, out string error)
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

        options = new RepositoryRemoveOptions(name);
        return true;
    }

    private static bool TryParseUpsert(string[] args, out string? name, out string? path, out string error)
    {
        name = null;
        path = null;
        error = string.Empty;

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
                case "--path":
                    path = pair.Value;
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

        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Option '--path' is required.";
            return false;
        }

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

internal static class RepositoryListFormat
{
    public const string Text = "text";
    public const string Json = "json";
}

internal sealed record RepositoryInitOptions(string RepositoryPath, string? RepositoryAlias);

internal sealed record RepositoryListOptions(string Format);

internal sealed record RepositoryAddOptions(string Name, string Path);

internal sealed record RepositoryUpdateOptions(string Name, string Path);

internal sealed record RepositoryRemoveOptions(string Name);
