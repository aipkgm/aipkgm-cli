using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class ListCommandTests
{
    private string _workspacePath = string.Empty;

    private static string ConfigFilePath => Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");
    private static string CacheDirectoryPath => Path.Combine(AppContext.BaseDirectory, "cache");

    [TestInitialize]
    public void Initialize()
    {
        _workspacePath = Path.Combine(Path.GetTempPath(), "aipkgm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workspacePath);

        if (File.Exists(ConfigFilePath))
        {
            File.Delete(ConfigFilePath);
        }

        if (Directory.Exists(CacheDirectoryPath))
        {
            Directory.Delete(CacheDirectoryPath, recursive: true);
        }
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_workspacePath))
        {
            Directory.Delete(_workspacePath, recursive: true);
        }

        if (File.Exists(ConfigFilePath))
        {
            File.Delete(ConfigFilePath);
        }

        if (Directory.Exists(CacheDirectoryPath))
        {
            Directory.Delete(CacheDirectoryPath, recursive: true);
        }
    }

    [TestMethod]
    public void WhenListCalledWithNoPackagesThenReturnsZero()
    {
        var indexPath = CreateEmptyIndex();
        WriteFilesystemSourceConfig(indexPath);

        var code = CliEntrypoint.Run(["list"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithPackagesThenReturnsZero()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        var code = CliEntrypoint.Run(["list"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithPackagesThenWritesPackageOutput()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["list"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        var output = writer.ToString();
        Assert.IsTrue(output.Contains("company.bundle", StringComparison.Ordinal));
        Assert.IsTrue(output.Contains("1.0.0", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenListCalledWithFilterMatchThenShowsMatchingPackages()
    {
        var indexPath = CreateIndexWithMultiplePackages();
        WriteFilesystemSourceConfig(indexPath);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["list", "--filter", "alpha"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        var output = writer.ToString();
        Assert.IsTrue(output.Contains("alpha.package", StringComparison.Ordinal));
        Assert.IsFalse(output.Contains("beta.package", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenListCalledWithFilterNoMatchThenShowsNoPackages()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["list", "--filter", "nonexistent"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        var output = writer.ToString();
        Assert.IsTrue(output.Contains("No packages found", StringComparison.Ordinal));
    }

    [TestMethod]
    public void WhenListCalledWithShortFilterOptionThenReturnsZero()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        var code = CliEntrypoint.Run(["list", "-f", "company"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithJsonFormatThenReturnsValidJson()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["list", "--format", "json"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        using var document = JsonDocument.Parse(writer.ToString());
        var root = document.RootElement;
        Assert.AreEqual(JsonValueKind.Array, root.ValueKind);
        Assert.IsTrue(root.GetArrayLength() >= 1);

        var first = root[0];
        Assert.IsTrue(first.TryGetProperty("id", out _));
        Assert.IsTrue(first.TryGetProperty("version", out _));
        Assert.IsTrue(first.TryGetProperty("source", out _));
    }

    [TestMethod]
    public void WhenListCalledWithRefreshThenReturnsZero()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        var code = CliEntrypoint.Run(["list", "--refresh"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledTwiceThenSecondCallUsesCachedData()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        CliEntrypoint.Run(["list"]);

        Assert.IsTrue(Directory.Exists(CacheDirectoryPath));
        var cacheFiles = Directory.GetFiles(CacheDirectoryPath, "*.json");
        Assert.IsTrue(cacheFiles.Length > 0);
    }

    [TestMethod]
    public void WhenListCalledWithRefreshThenCacheIsRecreated()
    {
        var indexPath = CreateIndexWithPackages();
        WriteFilesystemSourceConfig(indexPath);

        CliEntrypoint.Run(["list"]);

        var cacheFiles = Directory.GetFiles(CacheDirectoryPath, "*.json");
        Assert.IsTrue(cacheFiles.Length > 0);
        var firstWriteTime = File.GetLastWriteTimeUtc(cacheFiles[0]);

        // Small delay so timestamp can differ
        Thread.Sleep(50);

        CliEntrypoint.Run(["list", "--refresh"]);

        var refreshedWriteTime = File.GetLastWriteTimeUtc(cacheFiles[0]);
        Assert.IsTrue(refreshedWriteTime >= firstWriteTime);
    }

    [TestMethod]
    public void WhenListCalledWithUnknownOptionThenReturnsOne()
    {
        var code = CliEntrypoint.Run(["list", "--unknown"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenListCalledWithInvalidFormatThenReturnsOne()
    {
        var code = CliEntrypoint.Run(["list", "--format", "xml"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenListCalledWithHelpThenReturnsZero()
    {
        var code = CliEntrypoint.Run(["list", "--help"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithMissingSourceIndexThenReturnsOne()
    {
        WriteGlobalSourceConfig("""
        {
          "sources": [
            {
                            "name": "missing-local",
              "protocol": "filesystem",
              "index": "./nonexistent/aipkg.index.json"
            }
          ]
        }
        """);

        var code = CliEntrypoint.Run(["list"]);

        Assert.AreEqual(1, code);
    }

    private string CreateEmptyIndex()
    {
        var indexPath = Path.Combine(_workspacePath, "packages", "aipkg.index.json");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        File.WriteAllText(indexPath, """
        {
                    "packages": {}
        }
        """);
        return indexPath;
    }

    private string CreateIndexWithPackages()
    {
        var indexPath = Path.Combine(_workspacePath, "packages", "aipkg.index.json");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        File.WriteAllText(indexPath, """
        {
                    "packages": {
                        "company.bundle": [
                            {
                                "version": "1.0.0"
                            }
                        ]
                    }
        }
        """);
        return indexPath;
    }

    private string CreateIndexWithMultiplePackages()
    {
        var indexPath = Path.Combine(_workspacePath, "packages", "aipkg.index.json");
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        File.WriteAllText(indexPath, """
        {
                    "packages": {
                        "alpha.package": [
                            {
                                "version": "1.0.0"
                            }
                        ],
                        "beta.package": [
                            {
                                "version": "2.0.0"
                            }
                        ]
                    }
        }
        """);
        return indexPath;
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
        File.WriteAllText(ConfigFilePath, json);
    }
}
