using Aipkgm.Manifest;

namespace Aipkgm.Packaging;

public sealed record AipkgPackageReadResult(
    string PackagePath,
    PackageManifest Manifest);
