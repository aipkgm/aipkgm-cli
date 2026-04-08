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

        if (kind != ArtifactKind.Instruction)
        {
            return ArtifactMetadataInferenceResult.Empty;
        }

        var normalizedPath = relativePath.Replace('\\', '/');

        if (IsKnownGlobalInstructionPath(normalizedPath))
        {
            return new ArtifactMetadataInferenceResult(InstructionScope.Global);
        }

        if (LooksLikeAdditionalInstruction(normalizedPath))
        {
            return new ArtifactMetadataInferenceResult(InstructionScope.Additional);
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
}

internal sealed record ArtifactMetadataInferenceResult(InstructionScope? InstructionScope)
{
    public static ArtifactMetadataInferenceResult Empty { get; } = new((InstructionScope?)null);
}
