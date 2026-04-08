using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class RepositoryInitCommandTests
{
    private static string ConfigFilePath => Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");

    private string _workspacePath = string.Empty;

    [TestInitialize]
    public void Initialize()
    {
        _workspacePath = Path.Combine(Path.GetTempPath(), "aipkgm-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_workspacePath);

        if (File.Exists(ConfigFilePath))
        {
            File.Delete(ConfigFilePath);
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
    }

    [TestMethod]
    public void Run_RepositoryInitWithPath_CreatesStateDirectoryAndReturnsZero()
    {
        var code = CliEntrypoint.Run(["repository", "init", "--path", _workspacePath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_RepositoryInitWithRegisterAs_WritesRepositoryAliasToGlobalConfig()
    {
        var code = CliEntrypoint.Run(["repository", "init", "--path", _workspacePath, "--register-as", "workspace"]);

        Assert.AreEqual(0, code);

        using var document = JsonDocument.Parse(File.ReadAllText(ConfigFilePath));
        var repositories = document.RootElement.GetProperty("repositories");
        Assert.AreEqual("workspace", repositories[0].GetProperty("name").GetString());
        Assert.AreEqual(Path.GetFullPath(_workspacePath), repositories[0].GetProperty("path").GetString());
    }

    [TestMethod]
    public void Run_RepositoryInitWhenAlreadyInitializedAndRegisterAs_WritesRepositoryAliasToGlobalConfig()
    {
        Directory.CreateDirectory(Path.Combine(_workspacePath, ".aipkgm"));

        var code = CliEntrypoint.Run(["repository", "init", "--path", _workspacePath, "--register-as", "workspace"]);

        Assert.AreEqual(0, code);

        using var document = JsonDocument.Parse(File.ReadAllText(ConfigFilePath));
        var repositories = document.RootElement.GetProperty("repositories");
        Assert.AreEqual("workspace", repositories[0].GetProperty("name").GetString());
    }

    [TestMethod]
    public void Run_RepositoryInitWithPath_CreatesAipkgmDirectory()
    {
        CliEntrypoint.Run(["repository", "init", "--path", _workspacePath]);

        var stateDirectoryPath = Path.Combine(_workspacePath, ".aipkgm");
        Assert.IsTrue(Directory.Exists(stateDirectoryPath));
    }

    [TestMethod]
    public void Run_RepositoryInitWhenAlreadyInitialized_ReturnsZero()
    {
        Directory.CreateDirectory(Path.Combine(_workspacePath, ".aipkgm"));

        var code = CliEntrypoint.Run(["repository", "init", "--path", _workspacePath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void Run_RepositoryInitWithUnknownOption_ReturnsOne()
    {
        var code = CliEntrypoint.Run(["repository", "init", "--unknown", _workspacePath]);

        Assert.AreEqual(1, code);
    }
}
