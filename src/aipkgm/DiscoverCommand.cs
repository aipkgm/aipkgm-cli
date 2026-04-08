namespace Aipkgm;

internal static class DiscoverCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm discover --source <directory> [--name <name>] [--output-dir <directory>] [--stdout] [--infer]
        Options:
          --source, -s  Base directory to scan recursively.
          --name, -n    Output file name prefix. Defaults to current local timestamp (yyyyMMddHHmm).
          --output-dir, --outdir, -o  Output directory. Defaults to '<source>'.
          --stdout      Write the generated discover index to standard output.
          --infer       Infer optional artifact metadata such as instruction scope when the signal is strong.
        """;

    public static string Name => "discover";

    public static string Description => "Generate a discover index from artifact files.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<DiscoverOptions>(
            args,
            _usage,
            TryParse,
            static options => new DiscoverCommandHandler().Execute(options));
    }

    public static bool TryParse(string[] args, out DiscoverOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? sourceDirectory = null;
        string? outputDirectory = null;
        string? name = null;
        var writeToStdout = false;
        var inferMetadata = false;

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
                case "--output-dir":
                case "--outdir":
                case "-o":
                case "--name":
                case "-n":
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
                    else if (string.Equals(argument, "--name", StringComparison.Ordinal) || string.Equals(argument, "-n", StringComparison.Ordinal))
                    {
                        name = value;
                    }
                    else
                    {
                        outputDirectory = value;
                    }

                    break;
                case "--stdout":
                    writeToStdout = true;
                    break;
                case "--infer":
                    inferMetadata = true;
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

        if (writeToStdout && !string.IsNullOrWhiteSpace(outputDirectory))
        {
            error = "Options '--stdout' and '--output-dir' cannot be used together.";
            return false;
        }

        options = new DiscoverOptions(sourceDirectory, outputDirectory, name, writeToStdout, inferMetadata);
        return true;
    }
}

internal sealed record DiscoverOptions(string SourceDirectory, string? OutputDirectory, string? Name, bool WriteToStdout, bool InferMetadata);
