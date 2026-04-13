using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class RemoveCommandTests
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
    public void Run_RemoveWithInstalledPackage_ReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);

        var code = CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_RemoveWithInstalledPackage_DeletesTrackedFile()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.IsFalse(File.Exists(Path.Combine(repositoryPath, ".github", "instructions", "main.md")));
    }

    [TestMethod]
    public void Run_RemoveWithInstalledPackage_UpdatesInstallationState()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        var statePath = Path.Combine(repositoryPath, ".aipkgm", "installations.json");
        using var json = JsonDocument.Parse(File.ReadAllText(statePath));
        Assert.AreEqual(0, json.RootElement.GetProperty("Packages").GetArrayLength());
    }

    [TestMethod]
    public void Run_RemoveWithMissingPackage_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();

        var code = CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_RemoveWithoutTargetForMultipleInstallations_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath, "github-copilot/vs-code");
        InstallPackage(repositoryPath, "cursor/vs-code");

        var code = CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_RemoveWithTargetForMultipleInstallations_DeletesSelectedTargetOnly()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath, "github-copilot/vs-code");
        InstallPackage(repositoryPath, "cursor/vs-code");

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.IsFalse(File.Exists(Path.Combine(repositoryPath, ".github", "instructions", "main.md")));
        Assert.IsTrue(File.Exists(Path.Combine(repositoryPath, ".cursor", "instructions", "main.md")));
    }

    [TestMethod]
    public void Run_RemoveWithCanonicalTargetSelector_RemovesMatchingInstallation()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath, "github-copilot/vs-code");

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath, "--target", "github-copilot/vs-code"]);

        Assert.IsFalse(File.Exists(Path.Combine(repositoryPath, ".github", "instructions", "main.md")));
    }

    [TestMethod]
    public void Run_RemoveWithModifiedTrackedFileWithoutForce_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);
        File.WriteAllText(Path.Combine(repositoryPath, ".github", "instructions", "main.md"), "# modified");

        var code = CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_RemoveWithModifiedTrackedFileWithoutForce_KeepsTrackedFile()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);
        var installedFilePath = Path.Combine(repositoryPath, ".github", "instructions", "main.md");
        File.WriteAllText(installedFilePath, "# modified");

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.IsTrue(File.Exists(installedFilePath));
    }

    [TestMethod]
    public void Run_RemoveWithModifiedTrackedFileAndForce_DeletesTrackedFile()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);
        var installedFilePath = Path.Combine(repositoryPath, ".github", "instructions", "main.md");
        File.WriteAllText(installedFilePath, "# modified");

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath, "--force"]);

        Assert.IsFalse(File.Exists(installedFilePath));
    }

    [TestMethod]
    public void Run_RemoveWithMissingTrackedFile_ClearsInstallationState()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);
        File.Delete(Path.Combine(repositoryPath, ".github", "instructions", "main.md"));

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        var statePath = Path.Combine(repositoryPath, ".aipkgm", "installations.json");
        using var json = JsonDocument.Parse(File.ReadAllText(statePath));
        Assert.AreEqual(0, json.RootElement.GetProperty("Packages").GetArrayLength());
    }

    [TestMethod]
    public void Run_RemoveWithSingleTrackedFile_RemovesEmptyParentDirectory()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.IsFalse(Directory.Exists(Path.Combine(repositoryPath, ".github", "instructions")));
    }

    [TestMethod]
    public void Run_RemoveWithSiblingFile_KeepsNonEmptyParentDirectory()
    {
        var repositoryPath = CreateInitializedRepository();
        InstallPackage(repositoryPath);
        File.WriteAllText(Path.Combine(repositoryPath, ".github", "instructions", "other.md"), "# other");

        CliEntrypoint.Run(["remove", "company.bundle", "--path", repositoryPath]);

        Assert.IsTrue(Directory.Exists(Path.Combine(repositoryPath, ".github", "instructions")));
    }

    private void InstallPackage(string repositoryPath, string target = "github-copilot/vs-code")
    {
        var packagePath = CreatePackage();
        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", target]);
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
        var sourceDirectory = Path.Combine(_workspacePath, "package-src", Guid.NewGuid().ToString("N"));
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

        var packagePath = Path.Combine(_workspacePath, "packages", $"bundle-{Guid.NewGuid():N}.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);

        return packagePath;
    }
}
