namespace Aipkgm;

/// <summary>
/// Delegate for command argument parsing following the TryParse pattern.
/// </summary>
internal delegate bool TryParseCommand<TOptions>(string[] args, out TOptions? options, out string error)
    where TOptions : class;

/// <summary>
/// Shared command execution pipeline that handles help detection, argument parsing,
/// handler invocation, and expected exception handling.
/// </summary>
internal static class CommandRunner
{
    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="args"/> is a single help flag (<c>--help</c> or <c>-h</c>).
    /// </summary>
    public static bool IsHelpRequested(string[] args)
    {
        return args.Length == 1
            && (string.Equals(args[0], "--help", StringComparison.OrdinalIgnoreCase)
                || string.Equals(args[0], "-h", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Default exception filter covering common CLI operation failures.
    /// </summary>
    public static bool IsExpectedCliException(Exception ex)
    {
        return ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException;
    }

    /// <summary>
    /// Runs the standard command pipeline: help check, parse, handle, catch expected errors.
    /// </summary>
    public static int Execute<TOptions>(
        string[] args,
        string usage,
        TryParseCommand<TOptions> tryParse,
        Func<TOptions, int> handle,
        Func<Exception, bool>? isExpected = null)
        where TOptions : class
    {
        if (IsHelpRequested(args))
        {
            Console.WriteLine(usage);
            return 0;
        }

        if (!tryParse(args, out var options, out var error))
        {
            Console.Error.WriteLine(error);
            Console.WriteLine(usage);
            return 1;
        }

        try
        {
            return handle(options!);
        }
        catch (Exception ex) when ((isExpected ?? IsExpectedCliException)(ex))
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
