using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;

namespace Aipkgm.Tests;

[TestClass]
public sealed class StatusCommandTests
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
    public void Run_StatusWithoutIntegrity_ListsDeployedArtifacts()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        InstallPackage(repositoryPath, packagePath);

        var (code, stdout, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "company.bundle@1.2.3 target=github-copilot/vs-code items=1");
        StringAssert.Contains(stdout, ".github/instructions/main.md (main)");
    }

    [TestMethod]
    public void Run_StatusWithIntegrity_OnOriginalInstall_ShowsOriginal()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        InstallPackage(repositoryPath, packagePath);

        var (code, stdout, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath, "--integrity"]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "status=Original");
        StringAssert.Contains(stdout, "Original .github/instructions/main.md (main)");
    }

    [TestMethod]
    public void Run_StatusWithIntegrity_OnModifiedInstall_ShowsModified()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        InstallPackage(repositoryPath, packagePath);
        File.WriteAllText(Path.Combine(repositoryPath, ".github", "instructions", "main.md"), "# modified");

        var (code, stdout, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath, "--integrity"]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "status=Modified");
        StringAssert.Contains(stdout, "Modified .github/instructions/main.md (main)");
    }

    [TestMethod]
    public void Run_StatusWithoutInitializedRepository_ReturnsOne()
    {
        var repositoryPath = Path.Combine(_workspacePath, "repo");
        Directory.CreateDirectory(repositoryPath);

        var (code, _, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_StatusWithJson_OutputsPackagesAndFiles()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        InstallPackage(repositoryPath, packagePath);

        var (code, stdout, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath, "--json"]);

        Assert.AreEqual(0, code);
        using var json = JsonDocument.Parse(stdout);
        var package = json.RootElement.GetProperty("packages")[0];
        Assert.AreEqual("company.bundle", package.GetProperty("packageId").GetString());
        Assert.AreEqual("github-copilot/vs-code", package.GetProperty("target").GetString());
        Assert.AreEqual("main", package.GetProperty("files")[0].GetProperty("artifactId").GetString());
    }

    [TestMethod]
    public void Run_StatusWithIntegrityAndJson_OutputsOriginalStatus()
    {
        var repositoryPath = CreateInitializedRepository();
        var packagePath = CreatePackage();
        InstallPackage(repositoryPath, packagePath);

        var (code, stdout, _) = RunCliWithCapturedOutput(["status", "--path", repositoryPath, "--integrity", "--json"]);

        Assert.AreEqual(0, code);
        using var json = JsonDocument.Parse(stdout);
        var package = json.RootElement.GetProperty("packages")[0];
        Assert.AreEqual("Original", package.GetProperty("status").GetString());
        Assert.AreEqual("Original", package.GetProperty("files")[0].GetProperty("status").GetString());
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

    private static void InstallPackage(string repositoryPath, string packagePath)
    {
        var code = CliEntrypoint.Run(["add", "--package", packagePath, "--path", repositoryPath, "--target", "github-copilot/vs-code"]);
        Assert.AreEqual(0, code);
    }

    private static (int ExitCode, string StdOut, string StdErr) RunCliWithCapturedOutput(string[] args)
    {
        var originalOut = Console.Out;
        var originalErr = Console.Error;
        var stdoutWriter = new StringWriter();
        var stderrWriter = new StringWriter();

        try
        {
            Console.SetOut(stdoutWriter);
            Console.SetError(stderrWriter);
            var exitCode = CliEntrypoint.Run(args);
            return (exitCode, stdoutWriter.ToString(), stderrWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalErr);
        }
    }
}
