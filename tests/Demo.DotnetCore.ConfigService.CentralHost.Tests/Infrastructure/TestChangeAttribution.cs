namespace Demo.DotnetCore.ConfigService.CentralHost.Tests.Infrastructure;

// 大部分測試與 POC-063 的變更資訊無關；這些多載提供固定值，讓測試專注在自己的主題。
internal static class TestChangeAttribution
{
    public const string ChangedBy = "test-author";

    public static ChangeAttribution Default { get; } = ChangeAttribution.FromValidated(ChangedBy, null);

    public static Task<ConfigurationCommandReceipt> SetAsync(
        this IConfigurationEntryStore store,
        ConfigurationEntryIdentity identity,
        string value,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken) =>
        store.SetAsync(identity, value, Default, createdAtUtc, cancellationToken);

    public static Task<RemoveStoreResult> RemoveAsync(
        this IConfigurationEntryStore store,
        ConfigurationEntryIdentity identity,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken) =>
        store.RemoveAsync(identity, Default, createdAtUtc, cancellationToken);
}
