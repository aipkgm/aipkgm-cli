using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aipkgm.Packaging.ManifestData;

internal static class ManifestJsonSerializerOptions
{
    public static readonly JsonSerializerOptions StrictRead = new()
    {
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static readonly JsonSerializerOptions StrictWrite = new(StrictRead)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
