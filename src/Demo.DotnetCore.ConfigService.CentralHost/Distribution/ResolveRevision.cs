using System.Security.Cryptography;
using System.Text.Json;

namespace Demo.DotnetCore.ConfigService.CentralHost;

// POC-062：依請求設定鍵的項目版本算出的不透明指紋，每次請求當場計算，不會儲存。
internal static class ResolveRevision
{
    internal const string Prefix = "r1-";
    private const int HashBytes = 12;

    internal static string Compute(EnvironmentName environment, IReadOnlyList<ResolvedKeyVersion> keyVersions)
    {
        var hash = SHA256.HashData(CanonicalUtf8(environment, keyVersions));
        return Prefix + Convert.ToHexString(hash, 0, HashBytes).ToLowerInvariant();
    }

    // 正規化輸入是一個 JSON 陣列，例如 ["UAT",["DEMO:LOCALFALLBACK",0],["DEMO:MESSAGE",3]]；
    // JSON 跳脫讓含有分隔字元的設定鍵也不會產生歧義。以不變文化轉成大寫，符合 POC-028
    // 依序數不分大小寫的識別方式，所以使用端請求時用什麼大小寫拼法都不影響結果。
    internal static byte[] CanonicalUtf8(EnvironmentName environment, IReadOnlyList<ResolvedKeyVersion> keyVersions)
    {
        var canonicalKeys = keyVersions
            .Select(static keyVersion => (Key: keyVersion.Key.ToUpperInvariant(), keyVersion.Version))
            .OrderBy(static keyVersion => keyVersion.Key, StringComparer.Ordinal)
            .ToArray();

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            writer.WriteStringValue(environment.Value.ToUpperInvariant());
            foreach (var (key, version) in canonicalKeys)
            {
                writer.WriteStartArray();
                writer.WriteStringValue(key);
                writer.WriteNumberValue(version);
                writer.WriteEndArray();
            }

            writer.WriteEndArray();
        }

        return stream.ToArray();
    }
}
