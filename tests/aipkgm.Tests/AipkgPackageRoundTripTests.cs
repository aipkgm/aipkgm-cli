using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Security.Cryptography;
using System.Text;

namespace Aipkgm.Tests;

[TestClass]
public sealed class AipkgPackageRoundTripTests
{
    private string _workspacePath = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _workspacePath = Path.Combine(Path.GetTempPath(), "aipkgm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workspacePath);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_workspacePath))
        {
            Directory.Delete(_workspacePath, recursive: true);
        }
    }

    [TestMethod]
    public void WriteThenRead_WithFileAndDirectoryArtifact_RoundTripsManifest()
    {
        var sourceDir = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(sourceDir);

        var instructionPath = Path.Combine(sourceDir, "artifacts", "instructions");
        Directory.CreateDirectory(instructionPath);
        File.WriteAllText(Path.Combine(instructionPath, "main.md"), "# instructions");

        var skillPath = Path.Combine(sourceDir, "artifacts", "skills", "design");
        Directory.CreateDirectory(skillPath);
        File.WriteAllText(Path.Combine(skillPath, "SKILL.md"), CreateValidSkillDocument("design", "Provides design guidance and when to use it for architecture or refactoring work."));

        var manifest = new PackageManifest(
            "1.0",
            "company.csharp-development",
            "1.0.0",
            "C# Development",
            "bundle",
            "Aipkgm",
            ["Aipkgm Team"],
            "MIT",
            "https://example.com/home",
            "https://example.com/repo",
            "https://example.com/docs",
            "1.0.0",
            ["csharp", "copilot"],
            [new PackageDependencyManifest("company.core", ">=1.0.0")],
            [
                new ArtifactManifest("main-instructions", ArtifactKind.Instruction, "artifacts/instructions/main.md", InstructionScope: InstructionScope.Global),
                new ArtifactManifest("design-skill", ArtifactKind.Skill, "artifacts/skills/design")
            ]);

        var packagePath = Path.Combine(_workspacePath, "out", "csharp-development.aipkg");
        var writer = new AipkgPackageWriter();
        var reader = new AipkgPackageReader();

        writer.Write(sourceDir, manifest, packagePath);
        var read = reader.Read(packagePath);

        Assert.AreEqual(manifest.SchemaVersion, read.Manifest.SchemaVersion);
        Assert.AreEqual(manifest.Id, read.Manifest.Id);
        Assert.AreEqual(manifest.Version, read.Manifest.Version);
        Assert.AreEqual(2, read.Manifest.Artifacts.Count);
        Assert.AreEqual("Aipkgm", read.Manifest.Publisher);
        Assert.AreEqual(1, read.Manifest.Dependencies.Count);

        var fileArtifact = read.Manifest.Artifacts.Single(artifact => artifact.Id == "main-instructions");
        Assert.AreEqual($"sha256:{ComputeFileContentHash(Path.Combine(instructionPath, "main.md"))}", fileArtifact.Integrity);

        var directoryArtifact = read.Manifest.Artifacts.Single(artifact => artifact.Id == "design-skill");
        Assert.AreEqual($"sha256:{ComputeDirectoryContentHash(skillPath)}", directoryArtifact.Integrity);
    }

    [TestMethod]
    public void WriteThenRead_WithGlobalAgent_RoundTripsAgentScope()
    {
        var sourceDir = Path.Combine(_workspacePath, "src-global-agent");
        Directory.CreateDirectory(sourceDir);
        File.WriteAllText(Path.Combine(sourceDir, "AGENTS.md"), "# canonical root agent");

        var manifest = new PackageManifest(
            "1.0",
            "company.global-agent",
            "1.0.0",
            "Global Agent",
            null,
            null,
            [],
            null,
            null,
            null,
            null,
            null,
            [],
            [],
            [new ArtifactManifest("claude-root", ArtifactKind.Agent, "AGENTS.md", AgentScope: AgentScope.Global, AgentRole: AgentRole.Primary, AppliesTo: ["**"])]);

        var packagePath = Path.Combine(_workspacePath, "out", "global-agent.aipkg");
        var writer = new AipkgPackageWriter();
        var reader = new AipkgPackageReader();

        writer.Write(sourceDir, manifest, packagePath);
        var read = reader.Read(packagePath);

        var agentArtifact = read.Manifest.Artifacts.Single(artifact => artifact.Id == "claude-root");
        Assert.AreEqual(AgentScope.Global, agentArtifact.AgentScope);
        Assert.AreEqual(AgentRole.Primary, agentArtifact.AgentRole);
        CollectionAssert.AreEqual(new[] { "**" }, agentArtifact.AppliesTo!.ToArray());
    }

    [TestMethod]
    public void Write_WhenSkillDoesNotFollowAgentSkillsSpec_Throws()
    {
        var sourceDir = Path.Combine(_workspacePath, "src");
        var skillPath = Path.Combine(sourceDir, "artifacts", "skills", "design");
        Directory.CreateDirectory(skillPath);
        File.WriteAllText(Path.Combine(skillPath, "SKILL.md"), "# skill");

        var manifest = new PackageManifest(
            "1.0",
            "company.skills",
            "1.0.0",
            "Skills",
            null,
            null,
            [],
            null,
            null,
            null,
            null,
            null,
            [],
            [],
            [new ArtifactManifest("design-skill", ArtifactKind.Skill, "artifacts/skills/design")]);

        var writer = new AipkgPackageWriter();
        var packagePath = Path.Combine(_workspacePath, "out", "invalid-skill.aipkg");

        var ex = Assert.ThrowsException<AipkgPackagingException>(() => writer.Write(sourceDir, manifest, packagePath));
        StringAssert.Contains(ex.Message, "must start with YAML frontmatter");
    }

    [TestMethod]
    public void Read_WhenPackagedSkillDoesNotFollowAgentSkillsSpec_Throws()
    {
        var packagePath = Path.Combine(_workspacePath, "invalid-skill.aipkg");
        using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
        {
            var manifestEntry = archive.CreateEntry("aipkg.json");
            using (var stream = manifestEntry.Open())
            using (var writer = new StreamWriter(stream))
            {
                writer.Write("""
                {
                  "schemaVersion": "1.0",
                  "id": "company.skills",
                  "version": "1.0.0",
                  "name": "Skills",
                  "artifacts": [
                    {
                      "id": "reviewer-skill",
                      "kind": "skill",
                      "path": "artifacts/skills/reviewer"
                    }
                  ]
                }
                """);
            }

            var skillEntry = archive.CreateEntry("artifacts/skills/reviewer/SKILL.md");
            using var skillStream = skillEntry.Open();
            using var skillWriter = new StreamWriter(skillStream);
            skillWriter.Write(CreateValidSkillDocument("different-name", "Reviews changes and explains when to use the skill during code review."));
        }

        var reader = new AipkgPackageReader();

        var ex = Assert.ThrowsException<AipkgPackagingException>(() => reader.Read(packagePath));
        StringAssert.Contains(ex.Message, "must use a 'name' field that matches the parent directory 'reviewer'");
    }

    [TestMethod]
    public void Read_WhenManifestEntryMissing_Throws()
    {
        var packagePath = Path.Combine(_workspacePath, "invalid.aipkg");
        using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry("artifacts/readme.txt");
            using var stream = entry.Open();
            using var writer = new StreamWriter(stream);
            writer.Write("x");
        }

        var reader = new AipkgPackageReader();

        var ex = Assert.ThrowsException<AipkgPackagingException>(() => reader.Read(packagePath));
        StringAssert.Contains(ex.Message, "aipkg.json");
    }

    [TestMethod]
    public void Write_WhenArtifactIsMissing_Throws()
    {
        var sourceDir = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(sourceDir);

        var manifest = new PackageManifest(
            "1.0",
            "company.csharp-development",
            "1.0.0",
            "C# Development",
            null,
            null,
            [],
            null,
            null,
            null,
            null,
            null,
            [],
            [],
            [new ArtifactManifest("missing", ArtifactKind.Prompt, "artifacts/prompts/missing.md")]);

        var writer = new AipkgPackageWriter();
        var packagePath = Path.Combine(_workspacePath, "out", "invalid.aipkg");

        Assert.ThrowsException<AipkgPackagingException>(() => writer.Write(sourceDir, manifest, packagePath));
    }

    private static string CreateValidSkillDocument(string name, string description)
    {
        return $$"""
        ---
        name: {{name}}
        description: {{description}}
        ---
        
        Use this skill when the task clearly matches the description.
        """;
    }

    private static string ComputeDirectoryContentHash(string directoryPath)
    {
        var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories)
            .Select(file => new
            {
                FilePath = file,
                RelativePath = Path.GetRelativePath(directoryPath, file).Replace('\\', '/')
            })
            .OrderBy(entry => entry.RelativePath, StringComparer.Ordinal);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        foreach (var file in files)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(file.RelativePath));
            hash.AppendData("\t"u8);
            hash.AppendData(Encoding.UTF8.GetBytes(ComputeFileContentHash(file.FilePath)));
            hash.AppendData("\n"u8);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string ComputeFileContentHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
