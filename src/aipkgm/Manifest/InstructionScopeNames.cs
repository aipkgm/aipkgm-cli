namespace Aipkgm.Manifest;

internal static class InstructionScopeNames
{
    public static string ToValue(InstructionScope scope)
    {
        return scope switch
        {
            InstructionScope.Global => "global",
            InstructionScope.Additional => "additional",
            _ => throw new InvalidOperationException($"Unsupported instruction scope '{scope}'.")
        };
    }

    public static bool TryParse(string? value, out InstructionScope scope)
    {
        scope = value switch
        {
            "global" => InstructionScope.Global,
            "additional" => InstructionScope.Additional,
            _ => default
        };

        return !string.IsNullOrWhiteSpace(value) && scope is InstructionScope.Global or InstructionScope.Additional;
    }
}
