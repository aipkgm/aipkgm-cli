namespace Aipkgm;

internal static class RemoveCommand
{
    private static readonly string _usage =
        """
        Usage: aipkgm remove <package-id> [--target <name>] [--path <directory>] [--force]
        Options:
          --target, -t  Install target to remove from when the package is installed multiple times.
          --path, -p    Repository path to remove from. Defaults to current directory.
          --force, -f   Remove tracked content even when integrity checks detect local modifications.
        """;

    public static string Name => "remove";

    public static string Description => "Remove an installed package from a repository.";

    public static int Execute(string[] args)
    {
        return CommandRunner.Execute<RemoveOptions>(
            args,
            _usage,
            TryParse,
            static options => new RemoveCommandHandler().Execute(options));
    }

    public static bool TryParse(string[] args, out RemoveOptions? options, out string error)
    {
        options = null;
        error = string.Empty;

        string? packageId = null;
        string? target = null;
        string? repositoryPath = null;
        var force = false;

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

            if (string.Equals(argument, "--force", StringComparison.Ordinal)
                || string.Equals(argument, "-f", StringComparison.Ordinal))
            {
                force = true;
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
                case "--target":
                case "-t":
                    target = value;
                    break;
                case "--path":
                case "-p":
                    repositoryPath = value;
                    break;
                default:
                    error = $"Unknown option '{argument}'.";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(packageId))
        {
            error = "A package id is required.";
            return false;
        }

        if (target is not null && string.IsNullOrWhiteSpace(target))
        {
            error = "Option '--target' cannot be empty.";
            return false;
        }

        repositoryPath ??= Directory.GetCurrentDirectory();
        options = new RemoveOptions(packageId, target, repositoryPath, force);
        return true;
    }
}

internal sealed record RemoveOptions(string PackageId, string? Target, string RepositoryPath, bool Force);
