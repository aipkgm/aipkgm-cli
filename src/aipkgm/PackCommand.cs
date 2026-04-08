using Aipkgm.Packaging;

namespace Aipkgm;

internal static class PackCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm pack --bundle <*.bundle.json> [--output <file.aipkg>]
        Options:
          --bundle, -b    Absolute path to a *.bundle.json file.
          --output, -o    Output package path (.aipkg). Optional. Defaults to '<bundle-dir>/<bundle-name>.aipkg'.
        """;

    public static string Name => "pack";

    public static string Description => "Produce a .aipkg package from a *.bundle.json definition.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<PackOptions>(
            args,
            _usage,
            TryParse,
            static options => new PackCommandHandler().Execute(options),
            static ex => ex is AipkgPackagingException || CommandRunner.IsExpectedCliException(ex));
    }

    public static bool TryParse(string[] args, out PackOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? bundle = null;
        string? output = null;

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
                case "--bundle":
                case "-b":
                    bundle = value;
                    break;
                case "--output":
                case "-o":
                    output = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(bundle))
        {
            error = "Option '--bundle' is required.";
            return false;
        }

        if (!Path.IsPathFullyQualified(bundle))
        {
            error = "Option '--bundle' must be an absolute file path.";
            return false;
        }

        if (Path.EndsInDirectorySeparator(bundle) || !Path.HasExtension(bundle))
        {
            error = "Option '--bundle' must include a file name.";
            return false;
        }

        options = PackOptions.FromBundle(bundle, output);
        return true;
    }
}

internal sealed record PackOptions
{
    public string BundlePath { get; }
    public string? OutputPackagePath { get; }

    private PackOptions(
        string bundlePath,
        string? outputPackagePath)
    {
        BundlePath = bundlePath;
        OutputPackagePath = outputPackagePath;
    }

    public static PackOptions FromBundle(string bundlePath, string? outputPackagePath) =>
        new(bundlePath, outputPackagePath);
}
