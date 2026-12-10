using System.Text.Json;
using System.Text.RegularExpressions;

namespace Demo.DotnetCore.ConfigService.Client;

// 從非 200 的 Problem Details 本文只取兩項資訊：穩定的錯誤代碼，以及用來找到 Central 日誌的 trace id。
// POC-039 禁止使用 Central 的原始文字，所以每個欄位都必須符合嚴格的格式。
internal sealed record CentralProblemReference(string? Code, string? TraceId)
{
    internal const string MediaType = "application/problem+json";

    internal static CentralProblemReference? Read(ReadOnlyMemory<byte> utf8Json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(utf8Json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            string? code = ReadMatching(document.RootElement, "code", CentralProblemFormats.Code());
            string? traceId = ReadMatching(document.RootElement, "traceId", CentralProblemFormats.TraceId());
            return code is null && traceId is null ? null : new CentralProblemReference(code, traceId);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadMatching(JsonElement root, string name, Regex format) =>
        root.TryGetProperty(name, out JsonElement property)
            && property.ValueKind == JsonValueKind.String
            && property.GetString() is { } value
            && format.IsMatch(value)
                ? value
                : null;
}

internal static partial class CentralProblemFormats
{
    // Central 的代碼是 snake_case 識別碼，例如 persistence_failure。\z 與 $ 不同，會拒絕結尾的換行。
    [GeneratedRegex(@"^[a-z][a-z0-9_]{0,63}\z", RegexOptions.CultureInvariant)]
    internal static partial Regex Code();

    // W3C traceparent（Activity.Id），或 ASP.NET Core 的後備 TraceIdentifier，例如 0HN1ABC:00000001。
    [GeneratedRegex(
        @"^([0-9a-f]{2}-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}|[0-9A-Z]{1,32}:[0-9A-F]{8})\z",
        RegexOptions.CultureInvariant)]
    internal static partial Regex TraceId();
}
