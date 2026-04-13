using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class UpdateCommandTests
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
    public void Run_UpdateOnInitializedRepository_ReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        var indexPath = Path.Combine(repositoryPath, "packages", "aipkg.index.json");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        File.WriteAllText(indexPath, """
        {
          "packages": {}
        }
        """);

        WriteFilesystemSourceConfig(indexPath);

        var code = CliEntrypoint.Run(["update", "--path", repositoryPath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_UpdateWithRegisteredRepositoryAlias_ReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        WriteRepositoryAliasConfig("workspace", repositoryPath);

        var code = CliEntrypoint.Run(["update", "--repository", "workspace"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_UpdateWithPathAndRepository_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();
        WriteRepositoryAliasConfig("workspace", repositoryPath);

        var code = CliEntrypoint.Run(["update", "--path", repositoryPath, "--repository", "workspace"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_UpdateOnInitializedRepository_CreatesGlobalConfigFile()
    {
        var repositoryPath = CreateInitializedRepository();

        CliEntrypoint.Run(["update", "--path", repositoryPath]);

        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        Assert.IsTrue(File.Exists(configPath));
    }

    [TestMethod]
    public void Run_UpdateOnNonInitializedRepository_ReturnsOne()
    {
        var repositoryPath = Path.Combine(_workspacePath, "repo");
        Directory.CreateDirectory(repositoryPath);

        var code = CliEntrypoint.Run(["update", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void Run_UpdateWithFilesystemSourceAndNewerPackageVersion_ReturnsZero()
    {
        var repositoryPath = CreateInitializedRepository();
        var indexPath = Path.Combine(repositoryPath, "packages", "aipkg.index.json");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        File.WriteAllText(indexPath, """
        {
          "packages": {
            "company.bundle": [
              {
                "version": "1.2.4"
              }
            ]
          }
        }
        """);

        WriteFilesystemSourceConfig(indexPath);

        File.WriteAllText(Path.Combine(repositoryPath, ".aipkgm", "installations.json"), """
        {
          "Packages": [
            {
              "PackageId": "company.bundle",
              "PackageVersion": "1.2.3",
              "Target": "github-copilot/vs-code",
              "PackagePath": "./packages/company.bundle.1.2.3.aipkg",
              "Files": [
                {
                  "ArtifactId": "main",
                  "Destination": ".github/copilot-instructions.md",
                  "Integrity": "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
                }
              ]
            }
          ]
        }
        """);

        var code = CliEntrypoint.Run(["update", "--path", repositoryPath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_UpdateWithMissingFilesystemIndex_ReturnsOne()
    {
        var repositoryPath = CreateInitializedRepository();

        WriteGlobalSourceConfig("""
        {
          "sources": [
            {
              "protocol": "filesystem",
              "index": "./packages/missing.index.json"
            }
          ]
        }
        """);

        var code = CliEntrypoint.Run(["update", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    private static void WriteFilesystemSourceConfig(string indexPath)
    {
        var normalizedPath = indexPath.Replace("\\", "/");
        var json = $$"""
        {
          "sources": [
            {
              "name": "local-test",
              "protocol": "filesystem",
              "index": "{{normalizedPath}}"
            }
          ]
        }
        """;
        WriteGlobalSourceConfig(json);
    }

    private static void WriteGlobalSourceConfig(string json)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
        File.WriteAllText(configPath, json);
    }

    private static void WriteRepositoryAliasConfig(string name, string repositoryPath)
    {
        var normalizedPath = Path.GetFullPath(repositoryPath).Replace("\\", "/");
        WriteGlobalSourceConfig($$"""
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

    private string CreateInitializedRepository()
    {
        var repositoryPath = Path.Combine(_workspacePath, "repo");
        Directory.CreateDirectory(repositoryPath);
        Directory.CreateDirectory(Path.Combine(repositoryPath, ".aipkgm"));
        return repositoryPath;
    }
}
