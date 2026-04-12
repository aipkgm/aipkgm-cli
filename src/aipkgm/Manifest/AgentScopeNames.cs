namespace Aipkgm.Manifest;

internal static class AgentScopeNames
{
    public static string ToValue(AgentScope scope)
    {
        return scope switch
        {
            AgentScope.Global => "global",
            AgentScope.Additional => "additional",
            _ => throw new InvalidOperationException($"Unsupported agent scope '{scope}'.")
        };
    }

    public static bool TryParse(string? value, out AgentScope scope)
    {
        scope = value switch
        {
            "global" => AgentScope.Global,
            "additional" => AgentScope.Additional,
            _ => default
        };

        return !string.IsNullOrWhiteSpace(value) && scope is AgentScope.Global or AgentScope.Additional;
    }
}