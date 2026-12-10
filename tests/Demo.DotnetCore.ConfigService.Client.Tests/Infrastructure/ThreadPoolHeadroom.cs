using System.Runtime.CompilerServices;

namespace Demo.DotnetCore.ConfigService.Client.Tests.Infrastructure;

// 有幾個測試會刻意佔住執行緒集區的執行緒（Blocking*Gate 輔助類別），而 xUnit 會平行執行測試類別。
// 預設的最小值是每個核心一個工作執行緒，佔住的執行緒可能讓另一個測試等待的工作排不到執行緒，
// 直到集區補上新執行緒為止；在 4 核心的機器上，這段等待曾超過 gate 的 5 秒安全逾時。
// 提高最小值可以消除這種飢餓，且不改變任何測試的斷言內容。
internal static class ThreadPoolHeadroom
{
#pragma warning disable CA2255 // 這是測試組件的初始化，不是給別人使用的程式庫。
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Raise()
    {
        ThreadPool.GetMinThreads(out int workerThreads, out int completionPortThreads);
        ThreadPool.SetMinThreads(Math.Max(workerThreads, 64), completionPortThreads);
    }
}
