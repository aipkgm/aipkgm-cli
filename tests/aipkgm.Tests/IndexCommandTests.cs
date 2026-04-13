using System.Text.Json;
using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class IndexCommandTests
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
    public void Run_IndexWithValidSource_ReturnsZero()
    {
        var sourcePath = CreateSourceWithPackages();

        var code = CliEntrypoint.Run(["index", "--source", sourcePath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_IndexWithValidSource_WritesDefaultOutputFile()
    {
        var sourcePath = CreateSourceWithPackages();

        CliEntrypoint.Run(["index", "--source", sourcePath]);

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_IndexWithValidSource_WritesIndexedPackages()
    {
        var sourcePath = CreateSourceWithPackages();

        CliEntrypoint.Run(["index", "--source", sourcePath]);

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var packages = document.RootElement.GetProperty("packages");

        Assert.AreEqual(2, packages.EnumerateObject().Count());
        Assert.IsTrue(packages.GetProperty("alpha.tools")[0].GetProperty("path").GetString()!.EndsWith(".aipkg", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_IndexWithMultipleVersions_GroupsThemUnderSinglePackageId()
    {
        var sourcePath = Path.Combine(_workspacePath, "multi-version-packages");
        Directory.CreateDirectory(sourcePath);

        CreatePackageFile(sourcePath, "company.bundle", "1.2.3", "Bundle 123");
        CreatePackageFile(sourcePath, "company.bundle", "1.2.4", "Bundle 124");

        CliEntrypoint.Run(["index", "--source", sourcePath]);

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var versions = document.RootElement.GetProperty("packages").GetProperty("company.bundle");

        Assert.AreEqual(2, versions.GetArrayLength());
        Assert.AreEqual("1.2.4", versions[0].GetProperty("version").GetString());
        Assert.AreEqual("1.2.3", versions[1].GetProperty("version").GetString());
    }

    [TestMethod]
    public void Run_IndexWithCustomOutput_WritesFileAtCustomPath()
    {
        var sourcePath = CreateSourceWithPackages();
        var outputPath = Path.Combine(sourcePath, "out", "repo.index.json");

        CliEntrypoint.Run(["index", "--source", sourcePath, "--output", outputPath]);

        Assert.IsTrue(File.Exists(outputPath));
    }

    [TestMethod]
    public void Run_IndexWithStdoutAndOutput_ReturnsError()
    {
        var sourcePath = CreateSourceWithPackages();
        var originalError = Console.Error;
        using var writer = new StringWriter();

        try
        {
            Console.SetError(writer);

            var code = CliEntrypoint.Run(["index", "--source", sourcePath, "--stdout", "--output", "repo.index.json"]);

            Assert.AreEqual(1, code);
        }
        finally
        {
            Console.SetError(originalError);
        }

        StringAssert.Contains(writer.ToString(), "Options '--stdout' and '--output' cannot be used together.");
    }

    [TestMethod]
    public void Run_IndexWithStdout_WritesJsonToStandardOutputOnly()
    {
        var sourcePath = CreateSourceWithPackages();
        var originalOut = Console.Out;
        using var writer = new StringWriter();

        try
        {
            Console.SetOut(writer);

            var code = CliEntrypoint.Run(["index", "--source", sourcePath, "--stdout"]);

            Assert.AreEqual(0, code);
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        Assert.IsFalse(File.Exists(outputPath));

        using var document = JsonDocument.Parse(writer.ToString());
        var packages = document.RootElement.GetProperty("packages");

        Assert.AreEqual(2, packages.EnumerateObject().Count());
    }

    [TestMethod]
    public void Run_IndexWithEmptySource_WritesEmptyPackagesObject()
    {
        var sourcePath = Path.Combine(_workspacePath, "empty");
        Directory.CreateDirectory(sourcePath);

        CliEntrypoint.Run(["index", "--source", sourcePath]);

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var packages = document.RootElement.GetProperty("packages");

        Assert.AreEqual(0, packages.EnumerateObject().Count());
    }

    [TestMethod]
    public void Run_IndexIgnoresNonAipkgFiles()
    {
        var sourcePath = Path.Combine(_workspacePath, "mixed");
        Directory.CreateDirectory(sourcePath);
        File.WriteAllText(Path.Combine(sourcePath, "readme.md"), "# readme");
        File.WriteAllText(Path.Combine(sourcePath, "notes.txt"), "notes");
        CreatePackageFile(sourcePath, "test.pkg", "1.0.0", "Test Package");

        CliEntrypoint.Run(["index", "--source", sourcePath]);

        var outputPath = Path.Combine(sourcePath, "aipkgm.index.json");
        using var document = JsonDocument.Parse(File.ReadAllText(outputPath));
        var packages = document.RootElement.GetProperty("packages");

        Assert.AreEqual(1, packages.EnumerateObject().Count());
    }

    private string CreateSourceWithPackages()
    {
        var sourcePath = Path.Combine(_workspacePath, "packages");
        Directory.CreateDirectory(sourcePath);

        CreatePackageFile(sourcePath, "alpha.tools", "1.0.0", "Alpha Tools");
        CreatePackageFile(sourcePath, "beta.helpers", "2.1.0", "Beta Helpers");

        return sourcePath;
    }

    private void CreatePackageFile(string directory, string packageId, string version, string name)
    {
        var sourceDirectory = Path.Combine(_workspacePath, "pkg-src", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(sourceDirectory, "artifacts", "instructions"));
        File.WriteAllText(Path.Combine(sourceDirectory, "artifacts", "instructions", "main.md"), "# main");

        var manifest = new PackageManifest(
            "1.0",
            packageId,
            version,
            name,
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

        var packagePath = Path.Combine(directory, $"{packageId}.{version}.aipkg");
        var writer = new AipkgPackageWriter();
        writer.Write(sourceDirectory, manifest, packagePath);
    }
}
