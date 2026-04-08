namespace Aipkgm.Manifest;

internal static class ArtifactKindNames
{
    public static string ToValue(ArtifactKind kind)
    {
        return kind switch
        {
            ArtifactKind.Instruction => "instruction",
            ArtifactKind.Agent => "agent",
            ArtifactKind.Skill => "skill",
            ArtifactKind.Prompt => "prompt",
            _ => throw new InvalidOperationException($"Unsupported artifact kind '{kind}'.")
        };
    }

    public static bool TryParse(string? value, out ArtifactKind kind)
    {
        kind = value switch
        {
            "instruction" => ArtifactKind.Instruction,
            "agent" => ArtifactKind.Agent,
            "skill" => ArtifactKind.Skill,
            "prompt" => ArtifactKind.Prompt,
            _ => default
        };

        return !string.IsNullOrWhiteSpace(value) && kind is ArtifactKind.Instruction or ArtifactKind.Agent or ArtifactKind.Skill or ArtifactKind.Prompt;
    }
}
