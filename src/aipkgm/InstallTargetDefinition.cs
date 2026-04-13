namespace Aipkgm;

internal sealed record InstallTargetDefinition(
    string Product,
    string Host,
    string RootPath)
{
    public string CanonicalName => $"{Product}/{Host}";
}

internal static class InstallTargetResolver
{
    private static readonly InstallTargetDefinition CopilotVsCode = new("github-copilot", "vs-code", ".github");
    private static readonly InstallTargetDefinition CopilotVisualStudio = new("github-copilot", "visual-studio", ".github");
    private static readonly InstallTargetDefinition CursorVsCode = new("cursor", "vs-code", ".cursor");
    private static readonly InstallTargetDefinition ClineVsCode = new("cline", "vs-code", ".cline");

    private static readonly IReadOnlyDictionary<string, InstallTargetDefinition> KnownSelectors =
        new Dictionary<string, InstallTargetDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["github-copilot/vs-code"] = CopilotVsCode,
            ["github-copilot/visual-studio"] = CopilotVisualStudio,
            ["cursor/vs-code"] = CursorVsCode,
            ["cline/vs-code"] = ClineVsCode
        };

    public static InstallTargetDefinition Resolve(string selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
        {
            throw new InvalidOperationException("Install target is required.");
        }

        var trimmedSelector = selector.Trim();
        if (KnownSelectors.TryGetValue(trimmedSelector, out var knownTarget))
        {
            return knownTarget;
        }

        if (trimmedSelector.Contains('/', StringComparison.Ordinal))
        {
            if (!TryParseCanonicalSelector(trimmedSelector, out var product, out var host))
            {
                throw new InvalidOperationException($"Install target '{selector}' is invalid.");
            }

            return new InstallTargetDefinition(product, host, $".ai/{product.ToLowerInvariant()}/{host.ToLowerInvariant()}");
        }

        throw new InvalidOperationException($"Install target '{selector}' is invalid.");
    }

    public static string Normalize(string selector)
    {
        return Resolve(selector).CanonicalName;
    }

    public static bool AreEquivalent(string leftSelector, string rightSelector)
    {
        return string.Equals(Normalize(leftSelector), Normalize(rightSelector), StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseCanonicalSelector(string selector, out string product, out string host)
    {
        product = string.Empty;
        host = string.Empty;

        var parts = selector.Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return false;
        }

        if (!IsPortableSegment(parts[0]) || !IsPortableSegment(parts[1]))
        {
            return false;
        }

        product = parts[0];
        host = parts[1];
        return true;
    }

    private static bool IsPortableSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value.Contains('/')
            || value.Contains('\\')
            || value.Contains("..", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_' or '.')
            {
                continue;
            }

            return false;
        }

        return true;
    }
}