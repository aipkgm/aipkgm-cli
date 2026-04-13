using Aipkgm.Packaging;

namespace Aipkgm;

internal static class AddCommand
{
    private const string DefaultTarget = "github-copilot/vs-code";
    private static readonly string _usage =
        """
        Usage: aipkgm add --package <file.aipkg> [--path <directory> | --repository <name>] [--target <name>]
           or: aipkgm add <package-id> --source <name> [--version <value>] [--path <directory> | --repository <name>] [--target <name>]
        Options:
          --package, -k     Path to the local package file to install.
          --source, -s      Source name for remote package resolution.
          --version, -v     Package version to install from the selected source.
          --path, -p        Repository path to install into. Defaults to current directory.
          --repository, -r  Registered repository alias to install into.
                    --target, -t      Install target. Defaults to 'github-copilot/vs-code'.
        """;

    public static string Name => "add";

    public static string Description => "Install a package into a repository.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<AddCommandOptions>(
            args,
            _usage,
            TryParse,
            static options => new AddCommandHandler().Execute(options),
            static ex => ex is AipkgPackagingException or HttpRequestException || CommandRunner.IsExpectedCliException(ex));
    }

    public static bool TryParse(string[] args, out AddCommandOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? packagePath = null;
        string? packageId = null;
        string? sourceName = null;
        string? version = null;
        string? repositoryPath = null;
        string? repositoryAlias = null;
        var target = DefaultTarget;

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];
            if (!argument.StartsWith("-", StringComparison.Ordinal))
            {
                if (packageId is not null)
                {
                    error = $"Unexpected argument '{argument}'.";
                    return false;
                }

                packageId = argument;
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
                case "--package":
                case "-k":
                    packagePath = value;
                    break;
                case "--source":
                case "-s":
                    sourceName = value;
                    break;
                case "--version":
                case "-v":
                    version = value;
                    break;
                case "--path":
                case "-p":
                    repositoryPath = value;
                    break;
                case "--repository":
                case "-r":
                    repositoryAlias = value;
                    break;
                case "--target":
                case "-t":
                    target = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(packagePath) && !string.IsNullOrWhiteSpace(packageId))
        {
            error = "Specify either '--package' or a package id, not both.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(packagePath) && string.IsNullOrWhiteSpace(packageId))
        {
            error = "A package reference is required.";
            return false;
        }

        if (!string.IsNullOrWhiteSpace(packagePath))
        {
            if (!string.IsNullOrWhiteSpace(sourceName))
            {
                error = "Option '--source' is only supported when installing by package id.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(version))
            {
                error = "Option '--version' is only supported when installing by package id.";
                return false;
            }
        }
        else if (string.IsNullOrWhiteSpace(sourceName))
        {
            error = "Option '--source' is required when installing by package id.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            error = "Option '--target' cannot be empty.";
            return false;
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

        options = new AddCommandOptions(packagePath, packageId, sourceName, version, repositoryPath, repositoryAlias, target);
        return true;
    }
}
