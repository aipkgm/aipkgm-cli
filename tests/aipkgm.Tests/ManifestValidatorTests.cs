using Aipkgm.Manifest;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aipkgm.Tests;

[TestClass]
public sealed class ManifestValidatorTests
{
    [TestMethod]
    public void Validate_WhenManifestIsValid_ReturnsValid()
    {
        var manifest = CreateValidManifest();

        var result = ManifestValidator.Validate(manifest);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void Validate_WhenSchemaVersionIsUnsupported_ReturnsError()
    {
        var manifest = CreateValidManifest() with { SchemaVersion = "2.0" };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "schemaVersion must be '1.0'.");
    }

    [TestMethod]
    public void Validate_WhenArtifactIdIsDuplicated_ReturnsError()
    {
        var duplicated = new ArtifactManifest("main", ArtifactKind.Agent, "artifacts/agents/other.agent.md");
        var manifest = CreateValidManifest() with
        {
            Artifacts = new List<ArtifactManifest>
            {
                new("main", ArtifactKind.Instruction, "artifacts/instructions/main.instructions.md", InstructionScope: InstructionScope.Global),
                duplicated
            }
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.id 'main' is duplicated.");
    }

    [TestMethod]
    public void Validate_WhenDependencyIdIsInvalid_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Dependencies =
            [
                new PackageDependencyManifest("unknown package", ">=1.0.0")
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "dependency.id 'unknown package' format is invalid.");
    }

    [TestMethod]
    public void Validate_WhenInstructionScopeIsMissingForInstruction_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Instruction, "artifacts/instructions/main.instructions.md")
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.instructionScope is required for instruction 'main'.");
    }

    [TestMethod]
    public void Validate_WhenInstructionScopeIsSetForNonInstruction_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "artifacts/agents/main.agent.md", InstructionScope: InstructionScope.Global)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.instructionScope is only valid for instruction 'main'.");
    }

    [TestMethod]
    public void Validate_WhenAgentScopeIsSetForNonAgent_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Prompt, "artifacts/prompts/main.prompt.md", AgentScope: AgentScope.Global)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.agentScope is only valid for agent 'main'.");
    }

    [TestMethod]
    public void Validate_WhenGlobalAgentPathIsUnsupported_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "artifacts/agents/main.agent.md", AgentScope: AgentScope.Global)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.path 'artifacts/agents/main.agent.md' is not a supported global agent file for 'main'.");
    }

    [TestMethod]
    public void Validate_WhenGlobalAgentPathIsRecognized_ReturnsValid()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "claude.md", AgentScope: AgentScope.Global)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void Validate_WhenAgentRoleIsSetForNonAgent_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Prompt, "artifacts/prompts/main.prompt.md", AgentRole: AgentRole.Subagent)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.agentRole is only valid for agent 'main'.");
    }

    [TestMethod]
    public void Validate_WhenAppliesToIsSetForNonAgent_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Prompt, "artifacts/prompts/main.prompt.md", AppliesTo: ["docs/**"])
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.appliesTo is only valid for agent 'main'.");
    }

    [TestMethod]
    public void Validate_WhenAppliesToContainsBlankEntry_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "claude.md", AgentScope: AgentScope.Global, AppliesTo: ["src/**", " "])
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.appliesTo entries must be non-empty for agent 'main'.");
    }

    [TestMethod]
    public void Validate_WhenAppliesToContainsDuplicates_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "claude.md", AgentScope: AgentScope.Global, AppliesTo: ["src/**", "src/**"])
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.appliesTo entry 'src/**' is duplicated for agent 'main'.");
    }

    [TestMethod]
    public void Validate_WhenAgentRoleAndAppliesToAreValid_ReturnsValid()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Agent, "claude.md", AgentScope: AgentScope.Global, AgentRole: AgentRole.Primary, AppliesTo: ["**"])
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void Validate_WhenArtifactPathIsAbsolute_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Artifacts =
            [
                new ArtifactManifest("main", ArtifactKind.Instruction, "/artifacts/instructions/main.instructions.md", InstructionScope: InstructionScope.Global)
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "artifact.path '/artifacts/instructions/main.instructions.md' is invalid.");
    }

    [TestMethod]
    public void Validate_WhenHomepageIsNotAbsoluteUri_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Homepage = "repo/home"
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "homepage must be an absolute URI.");
    }

    [TestMethod]
    public void Validate_WhenTagIsDuplicated_ReturnsError()
    {
        var manifest = CreateValidManifest() with
        {
            Tags =
            [
                "dotnet",
                "dotnet"
            ]
        };

        var result = ManifestValidator.Validate(manifest);

        CollectionAssert.Contains(result.Errors.ToList(), "tag 'dotnet' is duplicated.");
    }

    private static PackageManifest CreateValidManifest()
    {
        return new PackageManifest(
            "1.0",
            "company.csharp-development",
            "1.2.3",
            "C# Development",
            "Bundle",
            "Aipkgm",
            ["Aipkgm Team"],
            "MIT",
            "https://example.com/home",
            "https://example.com/repo",
            "https://example.com/docs",
            "1.0.0",
            ["dotnet"],
            [new PackageDependencyManifest("company.shared", ">=1.0.0")],
            [new ArtifactManifest("main", ArtifactKind.Instruction, "artifacts/instructions/main.instructions.md", InstructionScope: InstructionScope.Global)]);
    }
}
