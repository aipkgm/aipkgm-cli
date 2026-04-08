namespace Aipkgm;

internal static class ListCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm list [--filter <pattern>] [--format <text|json>] [--refresh]
        Options:
          --filter, -f  Filter packages by ID (substring, case-insensitive).
          --format      Output format. Defaults to 'text'.
          --refresh     Force cache refresh from sources.
        """;

    public static string Name => "list";

    public static string Description => "List available packages from configured sources.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<ListOptions>(
            args,
            _usage,
            TryParse,
            static options => new ListCommandHandler().Execute(options));
    }

    private static bool TryParse(string[] args, out ListOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? filter = null;
        var format = ListFormat.Text;
        var refresh = false;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{argument}'.";
                return false;
            }

            if (string.Equals(argument, "--refresh", StringComparison.Ordinal))
            {
                refresh = true;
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
                case "--filter":
                case "-f":
                    filter = value;
                    break;
                case "--format":
                    format = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (!string.Equals(format, ListFormat.Text, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(format, ListFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            error = "Option '--format' supports only 'text' or 'json'.";
            return false;
        }

        options = new ListOptions(filter, format.ToLowerInvariant(), refresh);
        return true;
    }
}

internal static class ListFormat
{
    public const string Text = "text";
    public const string Json = "json";
}

internal sealed record ListOptions(string? Filter, string Format, bool Refresh);
