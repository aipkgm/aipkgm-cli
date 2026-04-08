using Aipkgm.Packaging;

namespace Aipkgm;

internal static class InspectCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm inspect --package <*.aipkg> [--manifest] [--contents] [--format <text|json>]
        Options:
          --package, -p  Path to a *.aipkg file.
          --manifest     Display package manifest (aipkg.json).
          --contents     Display archive entry list.
          --format       Output format. Defaults to 'text'.
        If neither --manifest nor --contents is provided, both are displayed.
        """;

    public static string Name => "inspect";

    public static string Description => "Inspect a *.aipkg file and display manifest and/or package contents.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<InspectOptions>(
            args,
            _usage,
            TryParse,
            static options => new InspectCommandHandler().Execute(options),
            static ex => ex is AipkgPackagingException || CommandRunner.IsExpectedCliException(ex));
    }

    public static bool TryParse(string[] args, out InspectOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? packagePath = null;
        var format = InspectFormat.Text;
        var showManifest = false;
        var showContents = false;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{argument}'.";
                return false;
            }

            switch (argument)
            {
                case "--manifest":
                    showManifest = true;
                    break;
                case "--contents":
                    showContents = true;
                    break;
                case "--format":
                    if (i + 1 >= args.Length)
                    {
                        error = $"Missing value for option '{argument}'.";
                        return false;
                    }

                    format = args[++i];
                    break;
                case "--package":
                case "-p":
                    if (i + 1 >= args.Length)
                    {
                        error = $"Missing value for option '{argument}'.";
                        return false;
                    }

                    packagePath = args[++i];
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(packagePath))
        {
            error = "Option '--package' is required.";
            return false;
        }

        if (!packagePath.EndsWith(".aipkg", StringComparison.OrdinalIgnoreCase))
        {
            error = "Option '--package' must reference a '*.aipkg' file.";
            return false;
        }

        if (!string.Equals(format, InspectFormat.Text, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(format, InspectFormat.Json, StringComparison.OrdinalIgnoreCase))
        {
            error = "Option '--format' supports only 'text' or 'json'.";
            return false;
        }

        options = new InspectOptions(packagePath, format.ToLowerInvariant(), showManifest, showContents);
        return true;
    }
}

internal static class InspectFormat
{
    public const string Text = "text";
    public const string Json = "json";
}

internal sealed record InspectOptions(string PackagePath, string Format, bool ShowManifest, bool ShowContents);
