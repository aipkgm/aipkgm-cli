namespace Aipkgm;

internal static class BundleCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm bundle --discover <discover.json> --id <id> --version <version> --name <name> [--output <aipkgm.bundle.json>] [--infer]
        Options:
          --discover, -d       Path to an aipkgm.discover.json file.
          --id                 Package manifest id.
          --version            Package manifest version.
          --name               Package manifest name.
          --output, -o         Output bundle definition path. Defaults to '<discover-dir>/<name>.<version>.bundle.json'.
          --infer              Infer optional artifact metadata such as instruction scope when the signal is strong.
        """;

    public static string Name => "bundle";

    public static string Description => "Generate an aipkgm.bundle.json definition from discover output.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<BundleCommandOptions>(
            args,
            _usage,
            TryParse,
            static options => new BundleCommandHandler().Execute(options));
    }

    public static bool TryParse(string[] args, out BundleCommandOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? discover = null;
        string? output = null;
        string? id = null;
        string? version = null;
        string? name = null;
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
                case "--infer":
                    inferMetadata = true;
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
                case "--discover":
                case "-d":
                    discover = value;
                    break;
                case "--output":
                case "-o":
                    output = value;
                    break;
                case "--id":
                    id = value;
                    break;
                case "--version":
                    version = value;
                    break;
                case "--name":
                    name = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(discover))
        {
            error = "Option '--discover' is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            error = "Option '--id' is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            error = "Option '--version' is required.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Option '--name' is required.";
            return false;
        }

        options = new BundleCommandOptions(discover, output, id, version, name, inferMetadata);
        return true;
    }
}
