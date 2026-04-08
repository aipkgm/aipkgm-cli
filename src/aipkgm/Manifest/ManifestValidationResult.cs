namespace Aipkgm.Manifest;

public sealed record ManifestValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
