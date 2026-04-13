using Aipkgm.Manifest;

namespace Aipkgm;

internal sealed class ArtifactMetadataInference
{
    public ArtifactMetadataInferenceResult Infer(string relativePath, ArtifactKind kind)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Artifact path is required.", nameof(relativePath));
        }

        var normalizedPath = relativePath.Replace('\\', '/');

        if (kind == ArtifactKind.Instruction)
        {
            if (IsKnownGlobalInstructionPath(normalizedPath))
            {
                return new ArtifactMetadataInferenceResult(InstructionScope.Global, null);
            }

            if (LooksLikeAdditionalInstruction(normalizedPath))
            {
                return new ArtifactMetadataInferenceResult(InstructionScope.Additional, null);
            }

            return ArtifactMetadataInferenceResult.Empty;
        }

        if (kind == ArtifactKind.Agent)
        {
            if (IsKnownGlobalAgentPath(normalizedPath))
            {
                return new ArtifactMetadataInferenceResult(null, AgentScope.Global);
            }

            if (LooksLikeAdditionalAgent(normalizedPath))
            {
                return new ArtifactMetadataInferenceResult(null, AgentScope.Additional);
            }
        }

        return ArtifactMetadataInferenceResult.Empty;
    }

    private static bool IsKnownGlobalInstructionPath(string normalizedPath)
    {
        return string.Equals(normalizedPath, ".github/copilot-instructions.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, ".github/copilot.instructions.md", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeAdditionalInstruction(string normalizedPath)
    {
        var fileName = Path.GetFileName(normalizedPath);
        if (fileName.EndsWith(".instructions.md", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return segments.Any(static segment => string.Equals(segment, "instructions", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsKnownGlobalAgentPath(string normalizedPath)
    {
        if (normalizedPath.Contains('/', StringComparison.Ordinal))
        {
            return false;
        }

        return string.Equals(normalizedPath, "AGENTS.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "agents.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "claude.md", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedPath, "gemini.md", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeAdditionalAgent(string normalizedPath)
    {
        var fileName = Path.GetFileName(normalizedPath);
        if (fileName.EndsWith(".agent.md", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return segments.Any(static segment => string.Equals(segment, "agents", StringComparison.OrdinalIgnoreCase));
    }
}

internal sealed record ArtifactMetadataInferenceResult(InstructionScope? InstructionScope, AgentScope? AgentScope)
{
    public static ArtifactMetadataInferenceResult Empty { get; } = new((InstructionScope?)null, (AgentScope?)null);
}
