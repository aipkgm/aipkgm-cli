namespace Aipkgm;

internal static class UpdateCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm update [--path <directory> | --repository <name>]
        Options:
          --path, -p        Repository path to update. Defaults to current directory.
          --repository, -r  Registered repository alias to update.
        """;

    public static string Name => "update";

    public static string Description => "Update installed packages from configured sources.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<UpdateOptions>(
            args,
            _usage,
            TryParse,
            static options => new UpdateCommandHandler().Execute(options),
            static ex => ex is HttpRequestException || CommandRunner.IsExpectedCliException(ex));
    }

    public static bool TryParse(string[] args, out UpdateOptions? options, out string error)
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
                case "--repository":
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
            error = "Option '--repository' cannot be empty.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(repositoryPath) && !string.IsNullOrWhiteSpace(repositoryAlias))
        {
            error = "Specify either '--path' or '--repository', not both.";
            return false;
        }

        options = new UpdateOptions(repositoryPath, repositoryAlias);
        return true;
    }
}

internal sealed record UpdateOptions(string? RepositoryPath, string? RepositoryAlias);
