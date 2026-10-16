using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

const int warmup = 20000;
const int iterations = 200000;
var dispatcher = new Dispatcher();
var results = new List<object>();
foreach (var scenario in new[] { "none", "null", "completed", "both", "removed", "typed", "abort", "late", "existing-carrier" })
{
    var existing = dispatcher.InvokeAsync(Counters.Action);
    existing.Completed += Counters.Handler;
    existing.Completed -= Counters.Handler;
    Action step = scenario switch
    {
        "none" => () => { _ = dispatcher.InvokeAsync(Counters.Action); dispatcher.Pump(); },
        "null" => () =>
        {
            var operation = dispatcher.InvokeAsync(Counters.Action);
            operation.Completed += null;
            operation.Aborted += null;
            operation.Completed -= Counters.Handler;
            operation.Aborted -= Counters.Handler;
            dispatcher.Pump();
        },
        "typed" => () =>
        {
            var operation = dispatcher.InvokeAsync(Counters.Function);
            operation.Completed += Counters.Handler;
            dispatcher.Pump();
        },
        "abort" => () =>
        {
            var operation = dispatcher.InvokeAsync(Counters.Action);
            operation.Aborted += Counters.Handler;
            _ = operation.Abort();
            dispatcher.Pump();
        },
        "late" => () =>
        {
            var operation = dispatcher.InvokeAsync(Counters.Action);
            dispatcher.Pump();
            operation.Completed += Counters.Handler;
        },
        "existing-carrier" => () =>
        {
            existing.Completed += Counters.Handler;
            existing.Completed -= Counters.Handler;
        },
        _ => () =>
        {
            var operation = dispatcher.InvokeAsync(Counters.Action);
            operation.Completed += Counters.Handler;
            if (scenario == "both") operation.Aborted += Counters.Handler;
            if (scenario == "removed") operation.Completed -= Counters.Handler;
            dispatcher.Pump();
        },
    };
    for (var index = 0; index < warmup; index++) step();
    Counters.Calls = 0;
    _ = Stopwatch.GetTimestamp();
    var allocated = GC.GetAllocatedBytesForCurrentThread();
    var started = Stopwatch.GetTimestamp();
    for (var index = 0; index < iterations; index++) step();
    var elapsed = Stopwatch.GetTimestamp() - started;
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    var expectedCalls = scenario is "completed" or "both" or "typed" or "abort" ? iterations : 0;
    results.Add(new { scenario, iterations, bytesPerOperation = (double)allocated / iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, notifications = Counters.Calls, expectedCalls });
    if (Counters.Calls != expectedCalls || scenario is "none" or "null" && allocated != iterations * 168L || scenario == "existing-carrier" && allocated != 0)
    {
        throw new InvalidOperationException("Event allocation or delivery control failed: " + JsonSerializer.Serialize(results));
    }

    _ = existing.Abort();
    dispatcher.Pump();
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    product = typeof(DispatcherOperation).Assembly.Location,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(DispatcherOperation).Assembly.Location))),
    results,
    scope = "Post-only subscribed-event costs; no-subscriber/null168B and warmed existing-carrier0B are explicit controls. Cached callbacks and handlers; no native WPF performance claim.",
}, new JsonSerializerOptions { WriteIndented = true }));

internal static class Counters
{
    internal static readonly Action Action = static () => { };
    internal static readonly Func<int> Function = static () => 42;
    internal static readonly EventHandler Handler = static (_, _) => Calls++;
    internal static int Calls;
}
