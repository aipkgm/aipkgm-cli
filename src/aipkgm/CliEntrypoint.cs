namespace Aipkgm;

public static class CliEntrypoint
{
    private static readonly CommandRegistration[] _commandList =
    [
        new(BundleCommand.Name, BundleCommand.Execute, BundleCommand.Description),
        new(PackCommand.Name, PackCommand.Execute, PackCommand.Description),
        new(InspectCommand.Name, InspectCommand.Execute, InspectCommand.Description),
        new(AddCommand.Name, AddCommand.Execute, AddCommand.Description),
        new(RemoveCommand.Name, RemoveCommand.Execute, RemoveCommand.Description),
        new(StatusCommand.Name, StatusCommand.Execute, StatusCommand.Description),
        new(UpdateCommand.Name, UpdateCommand.Execute, UpdateCommand.Description),
        new(DiscoverCommand.Name, DiscoverCommand.Execute, DiscoverCommand.Description),
        new(IndexCommand.Name, IndexCommand.Execute, IndexCommand.Description),
        new(SourceCommand.Name, SourceCommand.Execute, SourceCommand.Description),
        new(RepositoryCommand.Name, RepositoryCommand.Execute, RepositoryCommand.Description),
        new(ListCommand.Name, ListCommand.Execute, ListCommand.Description),
    ];

    private static readonly Dictionary<string, CommandRegistration> _commands = _commandList
        .ToDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Executes the CLI command pipeline.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code.</returns>
    public static int Run(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length == 0)
        {
            WriteGeneralUsage();
            return 1;
        }

        var command = args[0];
        var commandArgs = args.Length > 1 ? args[1..] : [];

        if (_commands.TryGetValue(command, out var registration))
        {
            return registration.Execute(commandArgs);
        }

        Console.Error.WriteLine($"Unknown command '{command}'.");
        WriteGeneralUsage();
        return 1;
    }

    private static void WriteGeneralUsage()
    {
        Console.WriteLine("Usage: aipkgm <command> [options]");
        Console.WriteLine("Commands:");
        foreach (var command in _commandList)
        {
            Console.WriteLine($"  {command.Name,-16} {command.Description}");
        }
    }

    private sealed record CommandRegistration(string Name, Func<string[], int> Execute, string Description);
}
