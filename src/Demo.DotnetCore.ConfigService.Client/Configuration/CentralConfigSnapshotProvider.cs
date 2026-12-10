using Microsoft.Extensions.Configuration;

namespace Demo.DotnetCore.ConfigService.Client;

// 快照絕不會從 Central 重新載入。IConfiguration[key] 的寫入（WebHost.UseUrls、UseSetting）會呼叫每個
// provider 的 Set，所以 Set 保留預設的記憶體內行為，而不是讓使用端啟動失敗。
internal sealed class CentralConfigSnapshotProvider(
    IDictionary<string, string?> preparedValues) : ConfigurationProvider
{
    public override void Load() => Data = preparedValues;
}
