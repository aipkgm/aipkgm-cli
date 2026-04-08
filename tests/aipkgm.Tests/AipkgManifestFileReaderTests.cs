using Aipkgm.Manifest;
using Aipkgm.Packaging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aipkgm.Tests;

[TestClass]
public sealed class AipkgManifestFileReaderTests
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
    public void Read_WithValidManifest_ReturnsManifest()
    {
        var manifestPath = Path.Combine(_workspacePath, "aipkg.json");
        File.WriteAllText(manifestPath, """
        {
          "schemaVersion": "1.0",
          "id": "company.bundle",
          "version": "1.2.3",
          "name": "Bundle",
          "publisher": "Aipkgm",
          "authors": ["Aipkgm Team"],
          "license": "MIT",
          "homepage": "https://example.com/home",
          "repository": "https://example.com/repo",
          "documentation": "https://example.com/docs",
          "minClientVersion": "1.0.0",
          "tags": ["dotnet"],
          "dependencies": [
            {
              "id": "company.shared",
              "versionRange": ">=1.0.0"
            }
          ],
          "artifacts": [
            {
              "id": "global-instructions",
              "kind": "instruction",
              "path": "artifacts/instructions/copilot-instructions.md",
              "instructionScope": "global",
              "integrity": "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            },
            {
              "id": "documentation-instructions",
              "kind": "instruction",
              "path": "artifacts/instructions/documentation.instructions.md",
              "instructionScope": "additional"
            }
          ]
        }
        """);

        var reader = new AipkgManifestFileReader();

        var manifest = reader.Read(manifestPath);

        Assert.AreEqual("company.bundle", manifest.Id);
        Assert.AreEqual(InstructionScope.Global, manifest.Artifacts[0].InstructionScope);
    }

    [TestMethod]
    public void Read_WithUnknownJsonProperty_Throws()
    {
        var manifestPath = Path.Combine(_workspacePath, "aipkg.json");
        File.WriteAllText(manifestPath, """
        {
          "schemaVersion": "1.0",
          "id": "company.bundle",
          "version": "1.2.3",
          "name": "Bundle",
          "unknown": "x",
          "artifacts": [
            {
              "id": "main",
              "kind": "instruction",
              "path": "artifacts/instructions/main.instructions.md",
              "instructionScope": "global"
            }
          ]
        }
        """);

        var reader = new AipkgManifestFileReader();

        Assert.ThrowsException<AipkgPackagingException>(() => reader.Read(manifestPath));
    }

    [TestMethod]
    public void Read_WithMissingInstructionScope_Throws()
    {
        var manifestPath = Path.Combine(_workspacePath, "aipkg.json");
        File.WriteAllText(manifestPath, """
        {
          "schemaVersion": "1.0",
          "id": "company.bundle",
          "version": "1.2.3",
          "name": "Bundle",
          "artifacts": [
            {
              "id": "main",
              "kind": "instruction",
              "path": "artifacts/instructions/main.instructions.md"
            }
          ]
        }
        """);

        var reader = new AipkgManifestFileReader();

        Assert.ThrowsException<AipkgPackagingException>(() => reader.Read(manifestPath));
    }

    [TestMethod]
    public void Read_WithRemovedArtifactKind_Throws()
    {
        var manifestPath = Path.Combine(_workspacePath, "aipkg.json");
        File.WriteAllText(manifestPath, """
        {
          "schemaVersion": "1.0",
          "id": "company.bundle",
          "version": "1.2.3",
          "name": "Bundle",
          "artifacts": [
            {
              "id": "main",
              "kind": "memory",
              "path": "artifacts/memories/main.md"
            }
          ]
        }
        """);

        var reader = new AipkgManifestFileReader();

        Assert.ThrowsException<AipkgPackagingException>(() => reader.Read(manifestPath));
    }
}
