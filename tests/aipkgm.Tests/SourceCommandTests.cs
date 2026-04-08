using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

using Aipkgm;

namespace Aipkgm.Tests;

[TestClass]
public sealed class SourceCommandTests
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
        var code = CliEntrypoint.Run(["source", "list"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledThenCreatesConfigFileWithDefaultSource()
    {
        CliEntrypoint.Run(["source", "list"]);

        Assert.IsTrue(File.Exists(ConfigFilePath));

        var json = File.ReadAllText(ConfigFilePath);
        using var document = JsonDocument.Parse(json);
        var sources = document.RootElement.GetProperty("sources");
        Assert.AreEqual(1, sources.GetArrayLength());

        var first = sources[0];
        Assert.AreEqual("default", first.GetProperty("name").GetString());
        Assert.AreEqual("http", first.GetProperty("protocol").GetString());
        Assert.AreEqual("https://github.com/aipkgm/registry/aipkgm.index.json", first.GetProperty("index").GetString());
    }

    [TestMethod]
    public void WhenListCalledWithJsonFormatThenReturnsZero()
    {
        var code = CliEntrypoint.Run(["source", "list", "--format", "json"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenListCalledWithJsonFormatThenWritesJsonSources()
    {
        CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        using var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);

        try
        {
            CliEntrypoint.Run(["source", "list", "--format", "json"]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        using var document = JsonDocument.Parse(writer.ToString());
        var sources = document.RootElement.GetProperty("sources");
        Assert.IsTrue(sources.GetArrayLength() >= 1);
    }

    [TestMethod]
    public void WhenAddCalledWithValidInputsThenReturnsZero()
    {
        var code = CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenAddCalledThenWritesConfigFile()
    {
        CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        Assert.IsTrue(File.Exists(ConfigFilePath));

        var json = File.ReadAllText(ConfigFilePath);
        using var document = JsonDocument.Parse(json);
        var sources = document.RootElement.GetProperty("sources");
        Assert.IsTrue(sources.GetArrayLength() >= 1);
    }

    [TestMethod]
    public void WhenAddCalledWithDuplicateSourceThenReturnsOne()
    {
        CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        var code = CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test-2",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenRemoveCalledWithExistingSourceThenReturnsZero()
    {
        CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        var code = CliEntrypoint.Run([
            "source", "remove",
            "--name", "local-test"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenRmCalledWithExistingSourceThenReturnsZero()
    {
        CliEntrypoint.Run([
            "source", "add",
            "--name", "local-test",
            "--protocol", "filesystem",
            "--index", "./packages/aipkg.index.json"]);

        var code = CliEntrypoint.Run([
            "source", "rm",
            "--name", "local-test"]);

        Assert.AreEqual(0, code);
    }

    [TestMethod]
    public void WhenRemoveCalledWithMissingSourceThenReturnsOne()
    {
        var code = CliEntrypoint.Run([
            "source", "remove",
            "--name", "missing"]);

        Assert.AreEqual(1, code);
    }

    [TestMethod]
    public void WhenSourceCalledWithUnknownSubCommandThenReturnsOne()
    {
        var code = CliEntrypoint.Run(["source", "unknown"]);

        Assert.AreEqual(1, code);
    }
}
