namespace Aipkgm.Manifest;

public sealed record ArtifactManifest(
    string Id,
    ArtifactKind Kind,
    string Path,
    string? Integrity = null,
    InstructionScope? InstructionScope = null,
    AgentScope? AgentScope = null,
    AgentRole? AgentRole = null,
    IReadOnlyList<string>? AppliesTo = null);
