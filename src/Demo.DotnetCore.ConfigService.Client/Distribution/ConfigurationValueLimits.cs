using System.Text;

namespace Demo.DotnetCore.ConfigService.Client;

internal static class ConfigurationValueLimits
{
    // POC-050 限制單一純量值的大小，讓保存與傳輸的成本有上限。
    internal const int MaxConfigurationValueUtf8Bytes = 16 * 1024;

    internal static bool IsValid(string value) =>
        Encoding.UTF8.GetByteCount(value) <= MaxConfigurationValueUtf8Bytes;
}
