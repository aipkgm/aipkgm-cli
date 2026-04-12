using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;
using Aipkgm.Manifest;
using Aipkgm.Packaging;

namespace Aipkgm.Tests;

[TestClass]
public sealed class BundleCommandTests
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
    public void Run_BundleWithValidInputs_WritesBundleDefinition()
    {
        var (_, discoverPath) = CreateSourceWithDiscoverFile();
        var outputPath = Path.Combine(_workspacePath, "out", "aipkgm.bundle.json");

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", "company.bundle",
            "--version", "1.2.3",
            "--name", "Bundle Package",
            "--output", outputPath]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_BundleWithInfer_WritesExplicitInstructionScope()
    {
        var (sourcePath, discoverPath) = CreateSourceWithGlobalInstructionDiscoverFile();
        var outputPath = Path.Combine(sourcePath, "bundle.bundle.json");

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", "company.bundle",
            "--version", "1.2.3",
            "--name", "Bundle Package",
            "--output", outputPath,
            "--infer"]);

        Assert.AreEqual(0, code);

        var json = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifacts = json.RootElement.GetProperty("artifacts");

        Assert.AreEqual("global", artifacts[0].GetProperty("instructionScope").GetString());
    }

    [TestMethod]
    public void Run_BundleWithInfer_WritesExplicitAgentScopeForGlobalAgent()
    {
        var (sourcePath, discoverPath) = CreateSourceWithGlobalAgentDiscoverFile();
        var outputPath = Path.Combine(sourcePath, "bundle.bundle.json");

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", "company.bundle",
            "--version", "1.2.3",
            "--name", "Bundle Package",
            "--output", outputPath,
            "--infer"]);

        Assert.AreEqual(0, code);

        var json = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifact = json.RootElement.GetProperty("artifacts")[0];

        Assert.AreEqual("global", artifact.GetProperty("agentScope").GetString());
    }

    [TestMethod]
    public void Run_PackFromBundleDefinition_PreservesExplicitAgentRoleAndAppliesTo()
    {
        var (_, bundlePath) = CreateBundleDefinitionWithExplicitAgentMetadata();
        var outputPath = Path.Combine(_workspacePath, "out", "agent-metadata.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath, "--output", outputPath]);

        Assert.AreEqual(0, code);

        var reader = new AipkgPackageReader();
        var package = reader.Read(outputPath);
        var agentArtifact = package.Manifest.Artifacts.Single(static artifact => artifact.Id == "claude-root");

        Assert.AreEqual(AgentScope.Global, agentArtifact.AgentScope);
        Assert.AreEqual(AgentRole.Primary, agentArtifact.AgentRole);
        CollectionAssert.AreEqual(new[] { "**" }, agentArtifact.AppliesTo!.ToArray());
    }

    [TestMethod]
    public void Run_PackFromBundleDefinition_WritesArtifactIntegrity()
    {
        var (_, bundlePath) = CreateBundleDefinition();
        var outputPath = Path.Combine(_workspacePath, "out", "with-integrity.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath, "--output", outputPath]);

        Assert.AreEqual(0, code);

        var reader = new AipkgPackageReader();
        var package = reader.Read(outputPath);

        Assert.IsTrue(package.Manifest.Artifacts.All(static artifact => artifact.Integrity is not null && artifact.Integrity.StartsWith("sha256:", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Run_PackFromBundleWithoutInstructionScope_InferScopeAndReturnsZero()
    {
        var (_, bundlePath) = CreateBundleDefinition(includeInstructionScope: false);
        var outputPath = Path.Combine(_workspacePath, "out", "inferred.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath, "--output", outputPath]);

        Assert.AreEqual(0, code);

        var reader = new AipkgPackageReader();
        var package = reader.Read(outputPath);
        var instructionArtifact = package.Manifest.Artifacts.Single(static artifact => artifact.Id == "docs.main");

        Assert.AreEqual(Aipkgm.Manifest.InstructionScope.Additional, instructionArtifact.InstructionScope);
    }

    [TestMethod]
    public void Run_PackWithoutOutput_UsesBundleDirectoryAndBundleName()
    {
        var (_, bundlePath) = CreateBundleDefinition(bundleFileName: "custom.bundle.json");
        var expectedOutputPath = Path.Combine(Path.GetDirectoryName(bundlePath)!, "custom.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(expectedOutputPath));
    }

    [TestMethod]
    public void Run_BundleWithoutOutput_UsesDefaultFilePath()
    {
        var (sourcePath, discoverPath) = CreateSourceWithDiscoverFile();
        const string manifestName = "Bundle Package";
        const string manifestVersion = "1.0.0";

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", "company.bundle",
            "--version", manifestVersion,
            "--name", manifestName]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(Path.Combine(sourcePath, $"{manifestName}.{manifestVersion}.bundle.json")));
    }

    [TestMethod]
    public void Run_Bundle_IgnoresUnknownDiscoverSection()
    {
        var (sourcePath, discoverPath) = CreateSourceWithDiscoverFileIncludingUnknown();
        const string manifestName = "Bundle Package";
        const string manifestVersion = "1.0.0";

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", "company.bundle",
            "--version", manifestVersion,
            "--name", manifestName]);

        Assert.AreEqual(0, code);

        var bundlePath = Path.Combine(sourcePath, $"{manifestName}.{manifestVersion}.bundle.json");
        var json = JsonDocument.Parse(File.ReadAllText(bundlePath));
        var artifacts = json.RootElement.GetProperty("discover").GetProperty("artifacts");
        var bundleArtifacts = json.RootElement.GetProperty("artifacts");

        Assert.IsFalse(artifacts.TryGetProperty("unknown", out _));
        Assert.IsTrue(artifacts.TryGetProperty("instruction", out _));
        Assert.AreEqual(2, bundleArtifacts.GetArrayLength());
    }

    [TestMethod]
    public void Run_BundleWithoutDiscover_ReturnsOne()
    {
        var code = CliEntrypoint.Run(["bundle"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_Bundle_WithManifestOptions_WritesComposedBundleFile()
    {
        var (sourcePath, discoverPath) = CreateSourceWithDiscoverFile();
        const string manifestId = "company.bundle";
        const string manifestVersion = "2.0.0";
        const string manifestName = "Bundle Package";

        var code = CliEntrypoint.Run([
            "bundle",
            "--discover", discoverPath,
            "--id", manifestId,
            "--version", manifestVersion,
            "--name", manifestName]);

        Assert.AreEqual(0, code);

        var bundlePath = Path.Combine(sourcePath, $"{manifestName}.{manifestVersion}.bundle.json");
        var json = JsonDocument.Parse(File.ReadAllText(bundlePath));
        var discover = json.RootElement.GetProperty("discover");
        var manifest = json.RootElement.GetProperty("manifest");
        var artifacts = json.RootElement.GetProperty("artifacts");

        Assert.AreEqual(Path.GetFullPath(sourcePath), discover.GetProperty("source").GetString());
        Assert.AreEqual(manifestId, manifest.GetProperty("id").GetString());
        Assert.AreEqual(manifestVersion, manifest.GetProperty("version").GetString());
        Assert.AreEqual(manifestName, manifest.GetProperty("name").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("description").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("publisher").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("license").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("homepage").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("repository").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("documentation").GetString());
        Assert.AreEqual(string.Empty, manifest.GetProperty("minClientVersion").GetString());
        Assert.AreEqual(0, manifest.GetProperty("authors").GetArrayLength());
        Assert.AreEqual(0, manifest.GetProperty("tags").GetArrayLength());
        Assert.AreEqual(0, manifest.GetProperty("dependencies").GetArrayLength());
        Assert.AreEqual(2, artifacts.GetArrayLength());
        Assert.IsFalse(json.RootElement.TryGetProperty("output", out _));
    }

    [TestMethod]
    public void Run_PackFromBundleDefinition_ReturnsZero()
    {
        var (_, bundlePath) = CreateBundleDefinition();
        var outputPath = Path.Combine(_workspacePath, "out", "from-pack.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath, "--output", outputPath]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_PackWithoutBundle_ReturnsOne()
    {
        var outputPath = Path.Combine(_workspacePath, "out", "from-pack.aipkg");

        var code = CliEntrypoint.Run(["pack", "--output", outputPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_PackWithRelativeBundlePath_ReturnsOne()
    {
        var outputPath = Path.Combine(_workspacePath, "out", "from-pack.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", "aipkgm.bundle.json", "--output", outputPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_PackWithDirectoryBundlePath_ReturnsOne()
    {
        var outputPath = Path.Combine(_workspacePath, "out", "from-pack.aipkg");
        var bundleDirectoryPath = _workspacePath + Path.DirectorySeparatorChar;

        var code = CliEntrypoint.Run(["pack", "--bundle", bundleDirectoryPath, "--output", outputPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_PackFromBundleDefinition_ExcludesUnknownEntries()
    {
        var (_, bundlePath) = CreateBundleDefinition(includeUnknown: true);
        var outputPath = Path.Combine(_workspacePath, "out", "from-pack.aipkg");

        var code = CliEntrypoint.Run(["pack", "--bundle", bundlePath, "--output", outputPath]);

        Assert.AreEqual(0, code);

        using var archive = System.IO.Compression.ZipFile.OpenRead(outputPath);
        var entryNames = archive.Entries.Select(e => e.FullName).ToList();
        Assert.IsFalse(entryNames.Any(n => n.Contains("unknown")), "Unknown entries should not be packaged.");
    }

    private (string DiscoverPath, string BundlePath) CreateBundleDefinition(bool includeUnknown = false, string bundleFileName = "aipkgm.bundle.json", bool includeInstructionScope = true)
    {
        var (sourcePath, discoverPath) = includeUnknown
            ? CreateSourceWithDiscoverFileIncludingUnknown()
            : CreateSourceWithDiscoverFile();

        var bundlePath = Path.Combine(_workspacePath, bundleFileName);
        var artifacts = includeInstructionScope
            ? new object[]
            {
                new { id = "docs.main", kind = "instruction", path = "docs/main.instructions.md", instructionScope = "additional" },
                new { id = ".github.skills.reviewer", kind = "skill", path = ".github/skills/reviewer" }
            }
            : new object[]
            {
                new { id = "docs.main", kind = "instruction", path = "docs/main.instructions.md" },
                new { id = ".github.skills.reviewer", kind = "skill", path = ".github/skills/reviewer" }
            };

        var bundleContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            discover = JsonDocument.Parse(File.ReadAllText(discoverPath)).RootElement.Clone(),
            artifacts,
            manifest = new
            {
                id = "company.from-bundle",
                version = "1.0.0",
                name = "From Bundle"
            }
        }, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(bundlePath, bundleContent);

        return (discoverPath, bundlePath);
    }

    private (string SourcePath, string DiscoverPath) CreateSourceWithDiscoverFile()
    {
        var sourcePath = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(Path.Combine(sourcePath, "docs"));
        File.WriteAllText(Path.Combine(sourcePath, "docs", "main.instructions.md"), "# instruction");

        var skillDir = Path.Combine(sourcePath, ".github", "skills", "reviewer");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), CreateValidSkillDocument("reviewer", "Reviews changes and explains when to use the skill during code review."));

        var discoverContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            source = sourcePath,
            output = "aipkgm.discover.json",
            artifacts = new Dictionary<string, object[]>
            {
                ["instruction"] = [new { path = "docs/main.instructions.md", source = "filename" }],
                ["skill"] = [new { path = ".github/skills/reviewer", source = "skill-folder" }]
            }
        }, new JsonSerializerOptions { WriteIndented = true });

        var discoverPath = Path.Combine(sourcePath, "aipkgm.discover.json");
        File.WriteAllText(discoverPath, discoverContent);

        return (sourcePath, discoverPath);
    }

    private (string SourcePath, string DiscoverPath) CreateSourceWithGlobalInstructionDiscoverFile()
    {
        var sourcePath = Path.Combine(_workspacePath, "global-src");
        Directory.CreateDirectory(Path.Combine(sourcePath, ".github"));
        File.WriteAllText(Path.Combine(sourcePath, ".github", "copilot-instructions.md"), "# global instruction");

        var discoverContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            source = sourcePath,
            output = "aipkgm.discover.json",
            artifacts = new Dictionary<string, object[]>
            {
                ["instruction"] = [new { path = ".github/copilot-instructions.md", source = "filename" }]
            }
        }, new JsonSerializerOptions { WriteIndented = true });

        var discoverPath = Path.Combine(sourcePath, "aipkgm.discover.json");
        File.WriteAllText(discoverPath, discoverContent);

        return (sourcePath, discoverPath);
    }

    private (string SourcePath, string DiscoverPath) CreateSourceWithDiscoverFileIncludingUnknown()
    {
        var sourcePath = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(Path.Combine(sourcePath, "docs"));
        File.WriteAllText(Path.Combine(sourcePath, "docs", "main.instructions.md"), "# instruction");

        var skillDir = Path.Combine(sourcePath, ".github", "skills", "reviewer");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), CreateValidSkillDocument("reviewer", "Reviews changes and explains when to use the skill during code review."));

        Directory.CreateDirectory(Path.Combine(sourcePath, "misc"));
        File.WriteAllText(Path.Combine(sourcePath, "misc", "random.txt"), "random");

        var discoverContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            source = sourcePath,
            output = "aipkgm.discover.json",
            artifacts = new Dictionary<string, object[]>
            {
                ["instruction"] = [new { path = "docs/main.instructions.md", source = "filename" }],
                ["skill"] = [new { path = ".github/skills/reviewer", source = "skill-folder" }],
                ["unknown"] = [new { path = "misc/random.txt", source = "unclassified" }]
            }
        }, new JsonSerializerOptions { WriteIndented = true });

        var discoverPath = Path.Combine(sourcePath, "aipkgm.discover.json");
        File.WriteAllText(discoverPath, discoverContent);

        return (sourcePath, discoverPath);
    }

    private (string SourcePath, string DiscoverPath) CreateSourceWithGlobalAgentDiscoverFile()
    {
        var sourcePath = Path.Combine(_workspacePath, "global-agent-src");
        Directory.CreateDirectory(sourcePath);
        File.WriteAllText(Path.Combine(sourcePath, "claude.md"), "# global agent");

        var discoverContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            source = sourcePath,
            output = "aipkgm.discover.json",
            artifacts = new Dictionary<string, object[]>
            {
                ["agent"] = [new { path = "claude.md", source = "root-filename" }]
            }
        }, new JsonSerializerOptions { WriteIndented = true });

        var discoverPath = Path.Combine(sourcePath, "aipkgm.discover.json");
        File.WriteAllText(discoverPath, discoverContent);

        return (sourcePath, discoverPath);
    }

    private (string DiscoverPath, string BundlePath) CreateBundleDefinitionWithExplicitAgentMetadata()
    {
        var (sourcePath, discoverPath) = CreateSourceWithGlobalAgentDiscoverFile();
        var bundlePath = Path.Combine(_workspacePath, "agent-metadata.bundle.json");
        var bundleContent = JsonSerializer.Serialize(new
        {
            schemaVersion = "1.0",
            discover = JsonDocument.Parse(File.ReadAllText(discoverPath)).RootElement.Clone(),
            artifacts = new object[]
            {
                new
                {
                    id = "claude-root",
                    kind = "agent",
                    path = "claude.md",
                    agentScope = "global",
                    agentRole = "primary",
                    appliesTo = new[] { "**" }
                }
            },
            manifest = new
            {
                id = "company.agent.metadata",
                version = "1.0.0",
                name = "Agent Metadata"
            }
        }, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(bundlePath, bundleContent);

        return (discoverPath, bundlePath);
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
}
