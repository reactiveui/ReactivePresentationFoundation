using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

const int Count = 1_000;
const int Reads = 100_000;
var getter = typeof(Style).GetProperty(nameof(Style.Setters))!.GetMethod!.CreateDelegate<Func<Style, object>>();
var seal = typeof(Style).GetMethod("Seal", Type.EmptyTypes)?.CreateDelegate<Action<Style>>();
var observations = new List<object>();
for (var index = 0; index < Count; index++)
{
    var warmed = CreateStyle();
    var border = new Border { Style = warmed };
    _ = border.Width;
}

var keep = new object[Count];
Measure("Style constructor", () =>
{
    for (var index = 0; index < Count; index++) keep[index] = new Style(typeof(Border));
}, Count);
Measure("Setter constructor", () =>
{
    for (var index = 0; index < Count; index++) keep[index] = new Setter(FrameworkElement.WidthProperty, 42d);
}, Count);
Measure("Style plus one setter", () =>
{
    for (var index = 0; index < Count; index++) keep[index] = CreateStyle();
}, Count);
var applicationStyles = Enumerable.Range(0, Count).Select(_ => CreateStyle()).ToArray();
Measure("New Border and first style application", () =>
{
    for (var index = 0; index < Count; index++) keep[index] = new Border { Style = applicationStyles[index] };
}, Count);
if (seal is not null)
{
    var sealStyles = Enumerable.Range(0, Count).Select(_ => CreateStyle()).ToArray();
    Measure("Explicit first seal", () =>
    {
        foreach (var style in sealStyles) seal(style);
    }, Count);
    var sealedStyle = sealStyles[0];
    Measure("Repeated seal", () =>
    {
        for (var index = 0; index < Reads; index++) seal(sealedStyle);
    }, Reads);
}

var retainedStyle = CreateStyle();
var warmElement = new Border { Style = retainedStyle };
var total = 0d;
Measure("Warm effective width read", () =>
{
    for (var index = 0; index < Reads; index++) total += warmElement.Width;
}, Reads);
if (total != Reads * 42d) throw new InvalidOperationException("Actual styled reads lost their value.");
var weak = ReleasedElement(retainedStyle);
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
var retainedElement = weak.IsAlive;
GC.KeepAlive(retainedStyle);
GC.KeepAlive(keep);
if (retainedElement) throw new InvalidOperationException("A retained style kept its released element alive.");
var runtime = typeof(Style).Assembly;
Console.WriteLine(JsonSerializer.Serialize(new
{
    framework = RuntimeInformation.FrameworkDescription,
    architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    runtime = runtime.Location,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(runtime.Location))),
    explicitSealAvailable = seal is not null,
    retainedElement,
    observations,
    scope = "Bounded current-thread managed allocations after warmup, including owned infrastructure; constructor/apply costs are not object sizes. Identical probe uses public reflection outside measured loops to accept the differing collection getter types. No timing or general speed claim."
}, new JsonSerializerOptions { WriteIndented = true }));

Style CreateStyle()
{
    var style = new Style(typeof(Border));
    _ = ((IList)getter(style)).Add(new Setter(FrameworkElement.WidthProperty, 42d));
    return style;
}

void Measure(string operation, Action action, int operations)
{
    var before = GC.GetAllocatedBytesForCurrentThread();
    action();
    var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    observations.Add(new { operation, operations, allocated, bytesPerOperation = allocated / operations });
}

[MethodImpl(MethodImplOptions.NoInlining)]
static WeakReference ReleasedElement(Style style)
{
    var border = new Border { Style = style };
    _ = border.Width;
    return new(border);
}
