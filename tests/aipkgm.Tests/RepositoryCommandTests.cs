using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class RepositoryCommandTests
{
    private static string ConfigFilePath => Path.Combine(AppContext.BaseDirectory, "aipkgm.config.json");

    [TestInitialize]
    public void Initialize()
    {
        if (File.Exists(ConfigFilePath))
        {
            File.Delete(ConfigFilePath);
        }
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(ConfigFilePath))
        {
            File.Delete(ConfigFilePath);
        }
    }

    [TestMethod]
    public void WhenListCalledThenReturnsZero()
    {
        var code = CliEntrypoint.Run(["repository", "list"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithJsonFormatThenWritesJsonRepositories()
    {
        var repositoryPath = CreateRepositoryPath("workspace");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", repositoryPath]);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["repository", "list", "--format", "json"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        using var document = JsonDocument.Parse(writer.ToString());
        var repositories = document.RootElement.GetProperty("repositories");
        Assert.AreEqual("workspace", repositories[0].GetProperty("name").GetString());
    }

    [TestMethod]
    public void WhenAddCalledWithValidInputsThenReturnsZero()
    {
        var repositoryPath = CreateRepositoryPath("workspace");

        var code = CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", repositoryPath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenAddCalledThenWritesConfigFile()
    {
        var repositoryPath = CreateRepositoryPath("workspace");

        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", repositoryPath]);

        using var document = JsonDocument.Parse(File.ReadAllText(ConfigFilePath));
        var repositories = document.RootElement.GetProperty("repositories");
        Assert.AreEqual(1, repositories.GetArrayLength());
        Assert.AreEqual("workspace", repositories[0].GetProperty("name").GetString());
    }

    [TestMethod]
    public void WhenAddCalledWithDuplicateRepositoryThenReturnsOne()
    {
        var firstPath = CreateRepositoryPath("workspace-a");
        var secondPath = CreateRepositoryPath("workspace-b");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", firstPath]);

        var code = CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", secondPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenUpdateCalledWithExistingRepositoryThenReturnsZero()
    {
        var firstPath = CreateRepositoryPath("workspace-a");
        var secondPath = CreateRepositoryPath("workspace-b");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", firstPath]);

        var code = CliEntrypoint.Run(["repository", "update", "--name", "workspace", "--path", secondPath]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenUpdateCalledThenReplacesConfiguredPath()
    {
        var firstPath = CreateRepositoryPath("workspace-a");
        var secondPath = CreateRepositoryPath("workspace-b");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", firstPath]);

        CliEntrypoint.Run(["repository", "update", "--name", "workspace", "--path", secondPath]);

        using var document = JsonDocument.Parse(File.ReadAllText(ConfigFilePath));
        var repositories = document.RootElement.GetProperty("repositories");
        Assert.AreEqual(Path.GetFullPath(secondPath), repositories[0].GetProperty("path").GetString());
    }

    [TestMethod]
    public void WhenUpdateCalledWithMissingRepositoryThenReturnsOne()
    {
        var repositoryPath = CreateRepositoryPath("workspace");

        var code = CliEntrypoint.Run(["repository", "update", "--name", "workspace", "--path", repositoryPath]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenRemoveCalledWithExistingRepositoryThenReturnsZero()
    {
        var repositoryPath = CreateRepositoryPath("workspace");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", repositoryPath]);

        var code = CliEntrypoint.Run(["repository", "remove", "--name", "workspace"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenRmCalledWithExistingRepositoryThenReturnsZero()
    {
        var repositoryPath = CreateRepositoryPath("workspace");
        CliEntrypoint.Run(["repository", "add", "--name", "workspace", "--path", repositoryPath]);

        var code = CliEntrypoint.Run(["repository", "rm", "--name", "workspace"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenRemoveCalledWithMissingRepositoryThenReturnsOne()
    {
        var code = CliEntrypoint.Run(["repository", "remove", "--name", "missing"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenRepositoryCalledWithUnknownSubCommandThenReturnsOne()
    {
        var code = CliEntrypoint.Run(["repository", "unknown"]);

        Assert.AreEqual(1, code);
    }

    private static string CreateRepositoryPath(string name)
    {
        var repositoryPath = Path.Combine(Path.GetTempPath(), "aipkgm-tests", Guid.NewGuid().ToString("N"), name);
        Directory.CreateDirectory(repositoryPath);
        return repositoryPath;
    }
}
