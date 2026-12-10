using Microsoft.Extensions.Configuration;

namespace Demo.DotnetCore.ConfigService.Client;

internal sealed class CentralConfigSnapshotSource : IConfigurationSource
{
    private readonly Dictionary<string, string?> _values;

    internal CentralConfigSnapshotSource(IReadOnlyDictionary<string, string> values)
    {
        _values = new Dictionary<string, string?>(
            values.Count,
            StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, string> pair in values)
        {
            _values.Add(pair.Key, pair.Value);
        }
    }

    // 每個 provider 拿到自己的副本，對其中一個已建置 provider 的記憶體內寫入，不會影響來源。
    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new CentralConfigSnapshotProvider(
            new Dictionary<string, string?>(_values, StringComparer.OrdinalIgnoreCase));
}
