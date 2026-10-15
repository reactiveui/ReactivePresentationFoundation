using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

const int Count = 500;
var observations = new List<object>();
foreach (var materializeTriggers in new[] { false, true })
{
    foreach (var setters in new[] { 0, 1, 5, 6, 32, 128 })
    {
        Observe($"One style, {setters} unique setters", () => CreateGraph(1, setters, materializeTriggers));
    }

    foreach (var depth in new[] { 8, 9, 32, 128 })
    {
        Observe($"BasedOn depth {depth}, one setter per style", () => CreateGraph(depth, 1, materializeTriggers));
    }

    void Observe(string operation, Func<Style> create)
    {
        for (var index = 0; index < 25; index++) create().Seal();
        var graphs = Enumerable.Range(0, Count).Select(_ => create()).ToArray();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        foreach (var graph in graphs) graph.Seal();
        var elapsedTicks = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        foreach (var graph in graphs)
        {
            if (!graph.IsSealed || !graph.Setters.IsSealed) throw new InvalidOperationException("A graph did not seal.");
        }

        observations.Add(new { operation, materializeTriggers, operations = Count, allocated, bytesPerOperation = (double)allocated / Count, elapsedTicks, stopwatchFrequency = Stopwatch.Frequency });
        GC.KeepAlive(graphs);
    }
}

var weak = ReleasedGraph();
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
if (weak.IsAlive) throw new InvalidOperationException("The completed seal retained its graph.");
var product = typeof(Style).Assembly.Location;
Console.WriteLine(JsonSerializer.Serialize(new
{
    framework = RuntimeInformation.FrameworkDescription,
    architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    product,
    productSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(product))),
    observerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Assembly.GetExecutingAssembly().Location))),
    runtimeHeapLimit = Environment.GetEnvironmentVariable("DOTNET_GCHeapHardLimit"),
    weakGraphReleased = !weak.IsAlive,
    observations,
    scope = "Same compiled observer: graph construction and warmup are outside measured current-thread seal allocations. Trigger materialization is reported separately. Timings are raw bounded observations, with no CPU ranking or general performance claim."
}, new JsonSerializerOptions { WriteIndented = true }));

static Style CreateGraph(int depth, int setters, bool materializeTriggers)
{
    Style? previous = null;
    for (var index = 0; index < depth; index++)
    {
        var style = previous is null ? new Style(typeof(Border)) : new Style(typeof(Border), previous);
        for (var setter = 0; setter < setters; setter++) style.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)setter));
        if (materializeTriggers) _ = style.Triggers;
        previous = style;
    }

    return previous!;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference ReleasedGraph()
{
    var style = CreateGraph(32, 6, true);
    style.Seal();
    return new(style);
}
