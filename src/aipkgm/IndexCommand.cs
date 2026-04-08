namespace Aipkgm;

internal static class IndexCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm index --source <directory> [--output <file>] [--stdout]
        Options:
          --source, -s  Base directory to scan recursively for .aipkg files.
          --output, -o  Output file path. Defaults to '<source>/aipkgm.index.json'.
          --stdout      Write the generated package index to standard output.
        """;

    public static string Name => "index";

    public static string Description => "Generate aipkgm.index.json from .aipkg package files.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<IndexOptions>(
            args,
            _usage,
            TryParse,
            static options => new IndexCommandHandler().Execute(options));
    }

    public static bool TryParse(string[] args, out IndexOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? sourceDirectory = null;
        string? outputPath = null;
        var writeToStdout = false;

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
                case "--source":
                case "-s":
                case "--output":
                case "-o":
                    if (i + 1 >= args.Length)
                    {
                        error = $"Missing value for option '{argument}'.";
                        return false;
                    }

                    var value = args[++i];
                    if (string.Equals(argument, "--source", StringComparison.Ordinal) || string.Equals(argument, "-s", StringComparison.Ordinal))
                    {
                        sourceDirectory = value;
                    }
                    else
                    {
                        outputPath = value;
                    }

                    break;
                case "--stdout":
                    writeToStdout = true;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(sourceDirectory))
        {
            error = "Option '--source' is required.";
            return false;
        }

        if (writeToStdout && !string.IsNullOrWhiteSpace(outputPath))
        {
            error = "Options '--stdout' and '--output' cannot be used together.";
            return false;
        }

        options = new IndexOptions(sourceDirectory, outputPath, writeToStdout);
        return true;
    }
}

internal sealed record IndexOptions(string SourceDirectory, string? OutputPath, bool WriteToStdout);
