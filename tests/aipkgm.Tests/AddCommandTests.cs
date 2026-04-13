using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class AddCommandTests
{
    private string _workspacePath = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _workspacePath = Path.Combine(Path.GetTempPath(), "aipkgm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workspacePath);

        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        if (File.Exists(configPath))
        {
            File.Delete(configPath);
        }
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_workspacePath))
        {
            Directory.Delete(_workspacePath, recursive: true);
        }

        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        if (File.Exists(configPath))
        {
            File.Delete(configPath);
        }
    }

    [TestMethod]
    public void Run_AddWithValidInputs_ReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_AddWithRegisteredRepositoryAlias_CreatesDestinationFile()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        WriteRepositoryAliasConfig("workspace", repositoryPath);

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--repository", "workspace", "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(Path.Combine(repositoryPath, ".github", "instructions", "main.md")));
    }

    [TestMethod]
    public void Run_AddWithPathAndRepository_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        WriteRepositoryAliasConfig("workspace", repositoryPath);

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--repository", "workspace"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddWithUnknownRepositoryAlias_ReturnsOne()
    {
        var packagePath = CreatePackage();

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--repository", "missing", "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddWithValidInputs_CreatesDestinationFile()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        var installedFile = Path.Combine(repositoryPath, ".github", "instructions", "main.md");
        Assert.IsTrue(File.Exists(installedFile));
    }

    [TestMethod]
    public void Run_AddWithCanonicalCursorTarget_CreatesCursorInstructionFile()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "cursor/vs-code"]);

        var installedFile = Path.Combine(repositoryPath, ".cursor", "instructions", "main.md");
        Assert.IsTrue(File.Exists(installedFile));
    }

    [TestMethod]
    public void Run_AddWithCanonicalCopilotVisualStudioTarget_CreatesGithubInstructionFile()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/visual-studio"]);

        var installedFile = Path.Combine(repositoryPath, ".github", "instructions", "main.md");
        Assert.IsTrue(File.Exists(installedFile));
    }

    [TestMethod]
    public void Run_AddWithCustomTarget_UsesFallbackConvention()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "vendorx/custom-host"]);

        var installedFile = Path.Combine(repositoryPath, ".ai", "vendorx", "custom-host", "instructions", "main.md");
        Assert.IsTrue(File.Exists(installedFile));
    }

    [TestMethod]
    public void Run_AddWithMultipleInstructions_UsesInstructionsFolder()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackageWithMultipleInstructions();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        var firstInstalledFile = Path.Combine(repositoryPath, ".github", "instructions", "main.md");
        var secondInstalledFile = Path.Combine(repositoryPath, ".github", "instructions", "extra.md");
        Assert.IsTrue(File.Exists(firstInstalledFile));
        Assert.IsTrue(File.Exists(secondInstalledFile));
    }

    [TestMethod]
    public void Run_AddWithGlobalAgent_InstallsItAtRepositoryRoot()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackageWithGlobalAgent();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.IsTrue(File.Exists(Path.Combine(repositoryPath, "AGENTS.md")));
    }

    [TestMethod]
    public void Run_AddWithAdditionalAgent_InstallsItUnderTargetAgentsDirectory()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackageWithAdditionalAgent();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.IsTrue(File.Exists(Path.Combine(repositoryPath, ".github", "agents", "reviewer.agent.md")));
    }

    [TestMethod]
    public void Run_AddWithValidInputs_CreatesGlobalConfigFile()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        Assert.IsFalse(File.Exists(configPath));
    }

    [TestMethod]
    public void Run_AddWithValidInputs_WritesIntegrityToInstallationState()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        var statePath = Path.Combine(repositoryPath, ".aipkgm", "installations.json");
        using var json = JsonDocument.Parse(File.ReadAllText(statePath));
        var installedPackage = json.RootElement.GetProperty("Packages")[0];
        Assert.AreEqual("github-copilot/vs-code", installedPackage.GetProperty("Target").GetString());

        var installedFile = installedPackage.GetProperty("Files")[0];

        Assert.IsTrue(installedFile.GetProperty("Integrity").GetString()!.StartsWith("sha256:", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_AddWhenMainInstructionFileExists_InstallsIntoInstructionsFolder()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        var destinationPath = Path.Combine(repositoryPath, ".github");
        Directory.CreateDirectory(destinationPath);
        File.WriteAllText(Path.Combine(destinationPath, "copilot-instructions.md"), "existing");

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(0, code);
        Assert.IsTrue(File.Exists(Path.Combine(destinationPath, "copilot-instructions.md")));
        Assert.IsTrue(File.Exists(Path.Combine(destinationPath, "instructions", "main.md")));
    }

    [TestMethod]
    public void Run_AddWithInvalidTarget_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "../bad-target"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddWithLegacyFlatTarget_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "copilot"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddWithoutPackageOption_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();

        var code = CliEntrypoint.Run(["add", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddByPackageIdWithoutSource_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();

        var code = CliEntrypoint.Run(["add", "company.bundle", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_AddByPackageIdWithFilesystemSource_InstallsLatestPackageVersion()
    {
        var repositoryPath = CreateInitializedRepository();
        var sourcePath = CreateIndexedSource(
            ("company.bundle", "1.2.3", "# main v123"),
            ("company.bundle", "1.2.4", "# main v124"));
        WriteFilesystemSourceConfig("local-test", Path.Combine(sourcePath, "aipkgm.index.json"));

        var code = CliEntrypoint.Run(["add", "company.bundle", "--source", "local-test", "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(0, code);
        Assert.AreEqual("# main v124", File.ReadAllText(Path.Combine(repositoryPath, ".github", "instructions", "main.md")));

        var statePath = Path.Combine(repositoryPath, ".aipkgm", "installations.json");
        using var json = JsonDocument.Parse(File.ReadAllText(statePath));
        Assert.AreEqual("1.2.4", json.RootElement.GetProperty("Packages")[0].GetProperty("PackageVersion").GetString());
    }

    [TestMethod]
    public void Run_AddWithInvalidSourcesConfiguration_ForLocalPackageReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        File.WriteAllText(configPath, """
        {
          "sources": [
            {
              "name": "broken",
              "protocol": "ftp",
              "index": "./packages/aipkg.index.json"
            }
          ]
        }
        """);

        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.AreEqual(0, code);
    }

    private string CreateInitializedRepository()
    {
        var repositoryPath = Path.Combine(_workspacePath, "repo");
        Directory.CreateDirectory(repositoryPath);
        Directory.CreateDirectory(Path.Combine(repositoryPath, ".aipkgm"));
        return repositoryPath;
    }

    private string CreatePackage()
    {
        var sourceDirectory = Path.Combine(_workspacePath, "package-src");
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "artifacts", "instructions"));
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "instructions", "main.md"), "# main");

        var manifest = new PackageManifest(
            "1.0",
            "company.bundle",
            "1.2.3",
            "Bundle",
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
            [new ArtifactManifest("main", ArtifactKind.Instruction, "artifacts/instructions/main.md", InstructionScope: InstructionScope.Global)]);

        var packagePath = Path.Combine(_workspacePath, "packages", "bundle.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);

        return packagePath;
    }

    private string CreateIndexedSource(params (string PackageId, string Version, string Content)[] packages)
    {
        var sourcePath = Path.Combine(_workspacePath, "indexed-source", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourcePath);

        foreach (var package in packages)
        {
            CreatePackageFile(sourcePath, package.PackageId, package.Version, package.Content);
        }

        var code = CliEntrypoint.Run(["index", "--source", sourcePath]);
        Assert.AreEqual(0, code);

        return sourcePath;
    }

    private void CreatePackageFile(string directory, string packageId, string version, string content)
    {
        var sourceDirectory = Path.Combine(_workspacePath, "indexed-package-src", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "artifacts", "instructions"));
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "instructions", "main.md"), content);

        var manifest = new PackageManifest(
            "1.0",
            packageId,
            version,
            "Bundle",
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
            [new ArtifactManifest("main", ArtifactKind.Instruction, "artifacts/instructions/main.md", InstructionScope: InstructionScope.Global)]);

        var versionDirectory = Path.Combine(directory, version);
        Directory.CreateDirectory(versionDirectory);

        var packagePath = Path.Combine(versionDirectory, $"{packageId}.{version}.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);
    }

    private static void WriteFilesystemSourceConfig(string name, string indexPath)
    {
        var normalizedPath = indexPath.Replace("\\", "/");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json"), $$"""
        {
          "sources": [
            {
              "name": "{{name}}",
              "protocol": "filesystem",
              "index": "{{normalizedPath}}"
            }
          ]
        }
        """);
    }

    private static void WriteRepositoryAliasConfig(string name, string repositoryPath)
    {
        var normalizedPath = Path.GetFullPath(repositoryPath).Replace("\\", "/");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json"), $$"""
        {
          "repositories": [
            {
              "name": "{{name}}",
              "path": "{{normalizedPath}}"
            }
          ]
        }
        """);
    }

    private string CreatePackageWithMultipleInstructions()
    {
        var sourceDirectory = Path.Combine(_workspacePath, "package-src-multi");
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "artifacts", "instructions"));
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "instructions", "main.md"), "# main");
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "instructions", "extra.md"), "# extra");

        var manifest = new PackageManifest(
            "1.0",
            "company.bundle.multi",
            "1.2.3",
            "Bundle Multi",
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
            [
                new ArtifactManifest("main", ArtifactKind.Instruction, "artifacts/instructions/main.md", InstructionScope: InstructionScope.Global),
                new ArtifactManifest("extra", ArtifactKind.Instruction, "artifacts/instructions/extra.md", InstructionScope: InstructionScope.Additional)
            ]);

        var packagePath = Path.Combine(_workspacePath, "packages", "bundle-multi.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);

        return packagePath;
    }

    private string CreatePackageWithGlobalAgent()
    {
        var sourceDirectory = Path.Combine(_workspacePath, "package-src-agent-global");
        Directory.CreateDirectory(sourceDirectory);
        File.WriteAllText(Path.Combine(sourceDirectory, "AGENTS.md"), "# canonical global agent");

        var manifest = new PackageManifest(
            "1.0",
            "company.bundle.agent.global",
            "1.2.3",
            "Bundle Agent Global",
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
            [new ArtifactManifest("claude-root", ArtifactKind.Agent, "AGENTS.md", AgentScope: AgentScope.Global)]);

        var packagePath = Path.Combine(_workspacePath, "packages", "bundle-agent-global.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);

        return packagePath;
    }

    private string CreatePackageWithAdditionalAgent()
    {
        var sourceDirectory = Path.Combine(_workspacePath, "package-src-agent-additional");
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "artifacts", "agents"));
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "agents", "reviewer.agent.md"), "# reviewer agent");

        var manifest = new PackageManifest(
            "1.0",
            "company.bundle.agent.additional",
            "1.2.3",
            "Bundle Agent Additional",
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
            [new ArtifactManifest("reviewer", ArtifactKind.Agent, "artifacts/agents/reviewer.agent.md", AgentScope: AgentScope.Additional)]);

        var packagePath = Path.Combine(_workspacePath, "packages", "bundle-agent-additional.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);

        return packagePath;
    }
}
