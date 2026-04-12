namespace Aipkgm.Manifest;

internal static class AgentRoleNames
{
    public static string ToValue(AgentRole role)
    {
        return role switch
        {
            AgentRole.Primary => "primary",
            AgentRole.Subagent => "subagent",
            _ => throw new InvalidOperationException($"Unsupported agent role '{role}'.")
        };
    }

    public static bool TryParse(string? value, out AgentRole role)
    {
        role = value switch
        {
            "primary" => AgentRole.Primary,
            "subagent" => AgentRole.Subagent,
            _ => default
        };

        return !string.IsNullOrWhiteSpace(value) && role is AgentRole.Primary or AgentRole.Subagent;
    }
}