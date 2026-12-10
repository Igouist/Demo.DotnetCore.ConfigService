namespace Demo.DotnetCore.ConfigService.Client.Tests.Infrastructure;

// 每次重試會從佇列取出一個值，所以預期 N 次重試的測試至少要提供 N 個值。值用完時 Next() 會擲出例外，
// 在這些測試裡會表現為卡住，而不是明確的失敗。
internal sealed class FixedRetryJitter(params TimeSpan[] values) : IRetryJitter
{
    private readonly Queue<TimeSpan> _values = new(values);

    internal int CallCount { get; private set; }

    internal Action? OnNext { get; init; }

    public TimeSpan Next()
    {
        CallCount++;
        TimeSpan value = _values.Dequeue();
        OnNext?.Invoke();
        return value;
    }
}
