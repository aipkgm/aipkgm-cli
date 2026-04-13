using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class DiscoverCommandTests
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
    public void Run_DiscoverWithValidSource_ReturnsZero()
    {
        var sourcePath = CreateSourceWithArtifacts();

        var code = CliEntrypoint.Run(["discover", "--source", sourcePath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_DiscoverWithValidSource_WritesDefaultOutputFile()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_DiscoverWithShortNameOption_WritesNamedOutputFile()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "shortname";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "-n", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_DiscoverWithoutName_WritesTimestampBasedOutputFile()
    {
        var sourcePath = CreateSourceWithArtifacts();

        CliEntrypoint.Run(["discover", "--source", sourcePath]);

        var files = Directory.GetFiles(sourcePath, "*.discover.json", SearchOption.TopDirectoryOnly);
        Assert.AreEqual(1, files.Length);

        var fileName = Path.GetFileName(files[0]);
        Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(fileName, "^\\d{12}\\.discover\\.json$"));
    }

    [TestMethod]
    public void Run_DiscoverWithValidSource_WritesSourceDirectoryInOutput()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var source = document.RootElement.GetProperty("source").GetString();

        Assert.AreEqual(Path.GetFullPath(sourcePath), source);
    }

    [TestMethod]
    public void Run_DiscoverWithValidSource_WritesClassifiedArtifactsGroupedByType()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifacts = document.RootElement.GetProperty("artifacts");

        Assert.AreEqual(2, artifacts.GetProperty("instruction").GetArrayLength());
        Assert.AreEqual(1, artifacts.GetProperty("agent").GetArrayLength());
        Assert.AreEqual(1, artifacts.GetProperty("skill").GetArrayLength());
    }

    [TestMethod]
    public void Run_DiscoverWithoutInfer_DoesNotWriteInstructionScope()
    {
        var sourcePath = CreateSourceWithInferenceCandidates();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var instructions = document.RootElement.GetProperty("artifacts").GetProperty("instruction");

        Assert.IsFalse(instructions[0].TryGetProperty("instructionScope", out _));
    }

    [TestMethod]
    public void Run_DiscoverWithInfer_WritesInstructionScopes()
    {
        var sourcePath = CreateSourceWithInferenceCandidates();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName, "--infer"]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var instructions = document.RootElement.GetProperty("artifacts").GetProperty("instruction");

        Assert.AreEqual("global", instructions[0].GetProperty("instructionScope").GetString());
        Assert.AreEqual("additional", instructions[1].GetProperty("instructionScope").GetString());
    }

    [TestMethod]
    public void Run_DiscoverWithGlobalAgentRootFiles_ClassifiesThemAsAgents()
    {
        var sourcePath = CreateSourceWithGlobalAgentFiles();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var agents = document.RootElement.GetProperty("artifacts").GetProperty("agent");

        Assert.AreEqual(4, agents.GetArrayLength());
        CollectionAssert.AreEquivalent(
            new[] { "AGENTS.md", "claude.md", "gemini.md", "agents/helper.agent.md" },
            agents.EnumerateArray().Select(static item => item.GetProperty("path").GetString()).ToArray());
    }

    [TestMethod]
    public void Run_DiscoverWithLowercaseAgentsMd_ClassifiesItAsGlobalAgent()
    {
        var sourcePath = CreateSourceWithLowercaseGlobalAgentFile();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName, "--infer"]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var agents = document.RootElement.GetProperty("artifacts").GetProperty("agent")
            .EnumerateArray()
            .ToDictionary(item => item.GetProperty("path").GetString()!, StringComparer.Ordinal);

        Assert.AreEqual("global", agents["agents.md"].GetProperty("agentScope").GetString());
    }

    [TestMethod]
    public void Run_DiscoverWithInfer_WritesAgentScopes()
    {
        var sourcePath = CreateSourceWithGlobalAgentFiles();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName, "--infer"]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var agents = document.RootElement.GetProperty("artifacts").GetProperty("agent")
            .EnumerateArray()
            .ToDictionary(item => item.GetProperty("path").GetString()!, StringComparer.Ordinal);

        Assert.AreEqual("global", agents["AGENTS.md"].GetProperty("agentScope").GetString());
        Assert.AreEqual("global", agents["claude.md"].GetProperty("agentScope").GetString());
        Assert.AreEqual("global", agents["gemini.md"].GetProperty("agentScope").GetString());
        Assert.AreEqual("additional", agents["agents/helper.agent.md"].GetProperty("agentScope").GetString());
    }

    [TestMethod]
    public void Run_DiscoverWithCustomOutputDirectory_WritesFileInDirectory()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";
        var outputDirectory = Path.Combine(sourcePath, "out");
        var outputPath = Path.Combine(outputDirectory, $"{discoverName}.discover.json");

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName, "--output-dir", outputDirectory]);

        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_DiscoverWithNameAndShortOutputOption_WritesFileInDirectory()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var outputDirectory = Path.Combine(sourcePath, "out");
        var outputPath = Path.Combine(outputDirectory, "explicit.discover.json");

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", "explicit", "-o", outputDirectory]);

        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_DiscoverWithStdoutAndOutputDirectory_ReturnsError()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var originalError = Console.Error;
        using var writer = new StringWriter();

        try
        {
            Console.SetError(writer);

            var code = CliEntrypoint.Run(["discover", "--source", sourcePath, "--stdout", "--output-dir", "out"]);

            Assert.AreEqual(1, code);
        }
        finally
        {
            Console.SetError(originalError);
        }

        StringAssert.Contains(writer.ToString(), "Options '--stdout' and '--output-dir' cannot be used together.");
    }

    [TestMethod]
    public void Run_DiscoverWithStdout_WritesJsonToStandardOutputOnly()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var originalOut = Console.Out;
        using var writer = new StringWriter();

        try
        {
            Console.SetOut(writer);

            var code = CliEntrypoint.Run(["discover", "--source", sourcePath, "--stdout"]);

            Assert.AreEqual(0, code);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var files = Directory.GetFiles(sourcePath, "*.discover.json", SearchOption.TopDirectoryOnly);
        Assert.AreEqual(0, files.Length);

        using var document = JsonDocument.Parse(writer.ToString());
        var root = document.RootElement;

        Assert.AreEqual(Path.GetFullPath(sourcePath), root.GetProperty("source").GetString());
        Assert.AreEqual("-", root.GetProperty("output").GetString());
    }

    [TestMethod]
    public void Run_DiscoverSkillWithSubFiles_RegistersDirectoryAndSkipsContents()
    {
        var sourcePath = CreateSourceWithSkillSubFiles();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifacts = document.RootElement.GetProperty("artifacts");

        var skills = artifacts.GetProperty("skill");
        Assert.AreEqual(1, skills.GetArrayLength());

        var skillPath = skills[0].GetProperty("path").GetString();
        Assert.AreEqual(".github/skills/reviewer", skillPath);

        Assert.IsFalse(artifacts.TryGetProperty("unknown", out _), "Skill sub-files should not appear as unknown.");
    }

    [TestMethod]
    public void Run_DiscoverUnknownFilesAppearInUnknownGroup()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifacts = document.RootElement.GetProperty("artifacts");

        Assert.IsTrue(artifacts.TryGetProperty("unknown", out var unknowns));
        Assert.AreEqual(1, unknowns.GetArrayLength());
        Assert.AreEqual("misc/unknown.md", unknowns[0].GetProperty("path").GetString());
    }

    [TestMethod]
    public void Run_DiscoverWithValidSource_WritesGroupsInAlphabeticalOrderWithUnknownLast()
    {
        var sourcePath = CreateSourceWithArtifacts();
        var discoverName = "repo";

        CliEntrypoint.Run(["discover", "--source", sourcePath, "--name", discoverName]);

        var outputPath = Path.Combine(sourcePath, $"{discoverName}.discover.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var artifacts = document.RootElement.GetProperty("artifacts");

        var keys = artifacts.EnumerateObject().Select(p => p.Name).ToList();

        Assert.AreEqual("unknown", keys[^1], "The 'unknown' group should be last.");

        var keysWithoutUnknown = keys.Take(keys.Count - 1).ToList();
        CollectionAssert.AreEqual(keysWithoutUnknown.OrderBy(k => k, StringComparer.Ordinal).ToList(), keysWithoutUnknown, "Non-unknown groups should be sorted alphabetically.");
    }

    private string CreateSourceWithArtifacts()
    {
        var sourcePath = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(sourcePath);

        Directory.CreateDirectory(Path.Combine(sourcePath, "docs"));
        File.WriteAllText(Path.Combine(sourcePath, "docs", "main.instructions.md"), "# instruction");

        Directory.CreateDirectory(Path.Combine(sourcePath, "custom"));
        File.WriteAllText(Path.Combine(sourcePath, "custom", "assistant.agent.md"), "# agent");

        Directory.CreateDirectory(Path.Combine(sourcePath, "artifacts", "instructions"));
        File.WriteAllText(Path.Combine(sourcePath, "artifacts", "instructions", "workspace.md"), "# inferred by folder");

        Directory.CreateDirectory(Path.Combine(sourcePath, ".github", "skills", "reviewer"));
        File.WriteAllText(Path.Combine(sourcePath, ".github", "skills", "reviewer", "SKILL.md"), CreateValidSkillDocument("reviewer", "Reviews changes and explains when to use the skill during code review."));

        Directory.CreateDirectory(Path.Combine(sourcePath, "misc"));
        File.WriteAllText(Path.Combine(sourcePath, "misc", "unknown.md"), "# unknown");

        return sourcePath;
    }

    private string CreateSourceWithInferenceCandidates()
    {
        var sourcePath = Path.Combine(_workspacePath, "inference");
        Directory.CreateDirectory(sourcePath);

        Directory.CreateDirectory(Path.Combine(sourcePath, ".github", "instructions"));
        File.WriteAllText(Path.Combine(sourcePath, ".github", "copilot-instructions.md"), "# global");
        File.WriteAllText(Path.Combine(sourcePath, ".github", "instructions", "documentation.instructions.md"), "# additional");

        return sourcePath;
    }

    private string CreateSourceWithSkillSubFiles()
    {
        var sourcePath = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(sourcePath);

        var skillDir = Path.Combine(sourcePath, ".github", "skills", "reviewer");
        Directory.CreateDirectory(skillDir);
        File.WriteAllText(Path.Combine(skillDir, "SKILL.md"), CreateValidSkillDocument("reviewer", "Reviews changes and explains when to use the skill durant code review."));

        var referencesDir = Path.Combine(skillDir, "references");
        Directory.CreateDirectory(referencesDir);
        File.WriteAllText(Path.Combine(referencesDir, "api-spec.json"), "{}");
        File.WriteAllText(Path.Combine(referencesDir, "examples.md"), "# examples");

        return sourcePath;
    }

    private string CreateSourceWithGlobalAgentFiles()
    {
        var sourcePath = Path.Combine(_workspacePath, "agents-root");
        Directory.CreateDirectory(sourcePath);

        File.WriteAllText(Path.Combine(sourcePath, "AGENTS.md"), "# canonical global agents");
        File.WriteAllText(Path.Combine(sourcePath, "claude.md"), "# claude");
        File.WriteAllText(Path.Combine(sourcePath, "gemini.md"), "# gemini");

        Directory.CreateDirectory(Path.Combine(sourcePath, "agents"));
        File.WriteAllText(Path.Combine(sourcePath, "agents", "helper.agent.md"), "# helper agent");

        return sourcePath;
    }

    private string CreateSourceWithLowercaseGlobalAgentFile()
    {
        var sourcePath = Path.Combine(_workspacePath, "agents-root-lowercase");
        Directory.CreateDirectory(sourcePath);

        File.WriteAllText(Path.Combine(sourcePath, "agents.md"), "# lowercase global agents");

        return sourcePath;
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
