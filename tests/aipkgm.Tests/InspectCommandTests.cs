using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;

namespace Aipkgm.Tests;

[TestClass]
public sealed class InspectCommandTests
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
    public void Run_InspectWithoutPackage_ReturnsOne()
    {
        var (code, _, _) = RunCliWithCapturedOutput(["inspect"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_InspectWithManifest_ShowsManifestOnly()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--manifest"]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "Manifest:");
        StringAssert.Contains(stdout, "\"id\": \"company.inspect\"");
        Assert.IsFalse(stdout.Contains("Contents:", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_InspectWithContents_ShowsContentsOnly()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--contents"]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "Contents:");
        StringAssert.Contains(stdout, "aipkg.json");
        StringAssert.Contains(stdout, "docs/main.instructions.md");
        Assert.IsFalse(stdout.Contains("Manifest:", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_InspectWithoutMode_ShowsManifestAndContents()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath]);

        Assert.AreEqual(0, code);
        StringAssert.Contains(stdout, "Manifest:");
        StringAssert.Contains(stdout, "Contents:");
    }

    [TestMethod]
    public void Run_InspectWithJsonFormatAndManifest_OutputsManifestJsonOnly()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--manifest", "--format", "json"]);

        Assert.AreEqual(0, code);
        using var json = JsonDocument.Parse(stdout);
        Assert.IsTrue(json.RootElement.TryGetProperty("manifest", out var manifest));
        Assert.AreEqual("company.inspect", manifest.GetProperty("id").GetString());
        Assert.IsFalse(json.RootElement.TryGetProperty("contents", out _));
    }

    [TestMethod]
    public void Run_InspectWithJsonFormatAndContents_OutputsContentsJsonOnly()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--contents", "--format", "json"]);

        Assert.AreEqual(0, code);
        using var json = JsonDocument.Parse(stdout);
        Assert.IsTrue(json.RootElement.TryGetProperty("contents", out var contents));
        Assert.IsTrue(contents.EnumerateArray().Any(e => string.Equals(e.GetString(), "aipkg.json", StringComparison.Ordinal)));
        Assert.IsFalse(json.RootElement.TryGetProperty("manifest", out _));
    }

    [TestMethod]
    public void Run_InspectWithJsonFormatWithoutMode_OutputsManifestAndContents()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, stdout, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--format", "json"]);

        Assert.AreEqual(0, code);
        using var json = JsonDocument.Parse(stdout);
        Assert.IsTrue(json.RootElement.TryGetProperty("manifest", out _));
        Assert.IsTrue(json.RootElement.TryGetProperty("contents", out _));
    }

    [TestMethod]
    public void Run_InspectWithInvalidExtension_ReturnsOne()
    {
        var fakePath = Path.Combine(_workspacePath, "not-a-package.json");

        var (code, _, _) = RunCliWithCapturedOutput(["inspect", "--package", fakePath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_InspectWithInvalidFormat_ReturnsOne()
    {
        var packagePath = CreatePackage("inspect.bundle.aipkg");

        var (code, _, _) = RunCliWithCapturedOutput(["inspect", "--package", packagePath, "--format", "yaml"]);

        Assert.AreEqual(1, code);
    }

    private string CreatePackage(string packageFileName)
    {
        var sourceDir = Path.Combine(_workspacePath, "src");
        Directory.CreateDirectory(Path.Combine(sourceDir, "docs"));
        File.WriteAllText(Path.Combine(sourceDir, "docs", "main.instructions.md"), "# instruction");

        var manifest = new PackageManifest(
            "1.0",
            "company.inspect",
            "1.0.0",
            "Inspect Package",
            "Package for inspect command tests",
            "Aipkgm",
            ["Aipkgm Team"],
            "MIT",
            "https://example.com/home",
            "https://example.com/repo",
            "https://example.com/docs",
            "1.0.0",
            ["inspect"],
            [],
            [new ArtifactManifest("main-instructions", ArtifactKind.Instruction, "docs/main.instructions.md")]);

        var packagePath = Path.Combine(_workspacePath, packageFileName);
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDir, manifest, packagePath);

        return packagePath;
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
