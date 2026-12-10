using System.Text;

namespace Demo.DotnetCore.ConfigService.CentralHost;

internal static class ConfigurationValueLimits
{
    // POC-050 限制單一純量值的大小，避免它變成沒有上限的文件內容。
    public const int MaxConfigurationValueUtf8Bytes = 16 * 1024;

    public static bool IsValid(string? value) =>
        value is not null && Encoding.UTF8.GetByteCount(value) <= MaxConfigurationValueUtf8Bytes;
}
