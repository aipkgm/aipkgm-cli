namespace Aipkgm;

internal static class StatusCommand
{
    private const string TextFormat = "text";
    private const string JsonFormat = "json";
    private static readonly string _usage =
        """
        Usage: aipkgm status [--path <directory>] [--integrity] [--json]
        Options:
          --path, -p       Repository path to inspect. Defaults to current directory.
          --integrity, -i  Recompute deployed artifact hashes and flag modified content.
          --json           Emit structured JSON output.
        """;

    public static string Name => "status";

    public static string Description => "List deployed package artifacts and optionally verify integrity.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<StatusOptions>(
            args,
            _usage,
            TryParse,
            static options => new StatusCommandHandler().Execute(options));
    }

    public static bool TryParse(string[] args, out StatusOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? repositoryPath = null;
        var checkIntegrity = false;
        var format = TextFormat;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{argument}'.";
                return false;
            }

            if (string.Equals(argument, "--integrity", StringComparison.Ordinal)
                || string.Equals(argument, "-i", StringComparison.Ordinal))
            {
                checkIntegrity = true;
                continue;
            }

            if (string.Equals(argument, "--json", StringComparison.Ordinal))
            {
                format = JsonFormat;
                continue;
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
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (!string.Equals(format, TextFormat, StringComparison.Ordinal)
            && !string.Equals(format, JsonFormat, StringComparison.Ordinal))
        {
            error = "Status format must be 'text' or 'json'.";
            return false;
        }

        repositoryPath ??= Directory.GetCurrentDirectory();
        options = new StatusOptions(repositoryPath, checkIntegrity, format);
        return true;
    }
}

internal sealed record StatusOptions(string RepositoryPath, bool CheckIntegrity, string Format);
