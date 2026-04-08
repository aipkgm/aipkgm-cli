namespace Aipkgm;

internal static class PackageVersionComparer
{
    public static int Compare(string left, string right)
    {
        if (TryParseSemVer(left, out var leftVersion) && TryParseSemVer(right, out var rightVersion))
        {
            var core = leftVersion.Core.CompareTo(rightVersion.Core);
            if (core != 0)
            {
                return core;
            }

            if (leftVersion.PreRelease is null && rightVersion.PreRelease is null)
            {
                return 0;
            }

            if (leftVersion.PreRelease is null)
            {
                return 1;
            }

            if (rightVersion.PreRelease is null)
            {
                return -1;
            }

            return string.Compare(leftVersion.PreRelease, rightVersion.PreRelease, StringComparison.Ordinal);
        }

        return string.Compare(left, right, StringComparison.Ordinal);
    }

    private static bool TryParseSemVer(string version, out ParsedVersion parsedVersion)
    {
        parsedVersion = default;

        if (string.IsNullOrWhiteSpace(version))
        {
            return false;
        }

        var withoutMetadata = version.Split('+', 2, StringSplitOptions.None)[0];
        var split = withoutMetadata.Split('-', 2, StringSplitOptions.None);
        var corePart = split[0];
        var preRelease = split.Length > 1 ? split[1] : null;

        if (!Version.TryParse(corePart, out var coreVersion))
        {
            return false;
        }

        parsedVersion = new ParsedVersion(coreVersion, preRelease);
        return true;
    }

    private readonly record struct ParsedVersion(Version Core, string? PreRelease);
}
