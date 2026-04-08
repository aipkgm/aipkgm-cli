using System.Security.Cryptography;
using System.Text;

namespace Aipkgm.Packaging;

internal static class ArtifactIntegrityCalculator
{
    private const string AlgorithmPrefix = "sha256:";

    public static string ComputeForPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        if (File.Exists(path))
        {
            return AlgorithmPrefix + ComputeFileContentHash(path);
        }

        if (Directory.Exists(path))
        {
            return AlgorithmPrefix + ComputeDirectoryContentHash(path);
        }

        throw new FileNotFoundException($"Artifact path not found: '{path}'.", path);
    }

    public static bool TryComputeForPath(string path, out string? integrity)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Path is required.", nameof(path));
        }

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            integrity = null;
            return false;
        }

        integrity = ComputeForPath(path);
        return true;
    }

    private static string ComputeDirectoryContentHash(string directoryPath)
    {
        var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories)
            .Select(file => new
            {
                FilePath = file,
                RelativePath = Path.GetRelativePath(directoryPath, file).Replace('\\', '/')
            })
            .OrderBy(entry => entry.RelativePath, StringComparer.Ordinal);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        foreach (var file in files)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(file.RelativePath));
            hash.AppendData("\t"u8);
            hash.AppendData(Encoding.UTF8.GetBytes(ComputeFileContentHash(file.FilePath)));
            hash.AppendData("\n"u8);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string ComputeFileContentHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
