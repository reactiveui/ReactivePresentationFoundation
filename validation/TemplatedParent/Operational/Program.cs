using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

AssemblyLoadContext.Default.Resolving += static (context, name) =>
{
    var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
var parent = typeof(FrameworkElement).GetProperty("TemplatedParent")!.GetMethod!.CreateDelegate<Func<FrameworkElement, object?>>();
var results = new List<string>();
Check(parent(new FrameworkElement()) is null, "ordinary-null");
var singleSlot = typeof(FrameworkElement).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Count(field => field.Name.Contains("TemplatedParent", StringComparison.Ordinal));
Check(singleSlot == 1, "single-owner-slot");

var part = new Border { Name = "Part" };
using var ownerBinding = part.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { RelativeSource = new(RelativeSourceMode.TemplatedParent) });
var named = new Border { Name = "Source", Width = 12 };
var target = new Border();
var panel = new StackPanel();
_ = panel.Children.Add(named); _ = panel.Children.Add(target); _ = panel.Children.Add(part);
using var namedBinding = target.SetBinding(Canvas.LeftProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = "Source" });
var owner = new Probe { Opacity = .5, Template = new ControlTemplate { Factory = _ => panel } };
owner.RegisterName("Source", new Border { Width = 99 });
owner.Hook = () => Check(ReferenceEquals(parent(panel), owner) && ReferenceEquals(parent(part), owner) && part.Opacity == .5, "hook-origin-before-completion");
Check(owner.ApplyTemplate(), "first-apply");
Check(!owner.ApplyTemplate(), "repeat-no-op");
Check((double)target.GetValue(Canvas.LeftProperty)! == 12, "element-name-local");
named.Width = 25;
Check((double)target.GetValue(Canvas.LeftProperty)! == 25, "element-name-update");
owner.Opacity = .75;
Check(part.Opacity == .75, "relative-owner-update");
var replacement = new Border();
owner.Hook = null;
owner.Template = new ControlTemplate { Factory = _ => replacement };
Check(parent(panel) is null && parent(part) is null, "replace-clears-old-origin");
Check(owner.ApplyTemplate() && ReferenceEquals(parent(replacement), owner), "replace-admits-new-origin");
owner.Template = null;
Check(parent(replacement) is null, "retire-clears-new-origin");

var hidden = new Border();
var inner = new Control { Template = new ControlTemplate { Factory = _ => hidden } };
Check(inner.ApplyTemplate(), "inner-apply");
var outerRoot = new Border { Child = inner };
var outer = new Control { Template = new ControlTemplate { Factory = _ => outerRoot } };
Check(outer.ApplyTemplate() && ReferenceEquals(parent(inner), outer) && ReferenceEquals(parent(hidden), inner), "nested-origin-boundary");
outer.Template = null;
Check(parent(inner) is null && ReferenceEquals(parent(hidden), inner), "outer-retire-preserves-inner-origin");

var reusedPart = new Border();
var reusedRoot = new Border { Child = reusedPart };
var first = new Control(); var second = new Control();
var expected = new InvalidOperationException("original converter after transfer");
using var reentryBinding = reusedRoot.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity))
{
    RelativeSource = new(RelativeSourceMode.TemplatedParent),
    Converter = new CallbackConverter(() =>
    {
        if (!ReferenceEquals(parent(reusedRoot), first)) return;
        first.Template = null;
        second.Template = new ControlTemplate { Factory = _ => reusedRoot };
        Check(second.ApplyTemplate(), "reentrant-second-apply");
        throw expected;
    })
});
first.Template = new ControlTemplate { Factory = _ => reusedRoot };
Exception? actual = null;
try { _ = first.ApplyTemplate(); } catch (Exception exception) { actual = exception; }
Check(ReferenceEquals(actual, expected) && ReferenceEquals(parent(reusedRoot), second) && ReferenceEquals(parent(reusedPart), second), "reentrant-transfer-authority-and-original-failure");
Check(first.VisualChildren.Count == 0 && second.VisualChildren.Count == 1, "reentrant-transfer-tree");

var detached = Lifetime.Create();
for (var round = 0; round < 3; round++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
Check(!detached.Owner.IsAlive, "retired-binding-detaches-owner");
GC.KeepAlive(detached.Part);
var held = Lifetime.CreateHeld();
Lifetime.Collect();
Check(held.Owner.IsAlive, "held-owner-positive-control");
Lifetime.Release(held);
Lifetime.Collect();
Check(!held.Owner.IsAlive && parent(held.Part) is null, "released-owner-with-retained-binding-part");
GC.KeepAlive(held.Part);
var dataRoot = new Border();
var data = new DataTemplate { Factory = _ => dataRoot };
Check(ReferenceEquals(data.LoadContent(), dataRoot) && parent(dataRoot) is null, "standalone-data-load-has-no-origin");
Exception? foreignRead = null; Exception? foreignMutation = null;
var thread = new Thread(() => { try { _ = parent(owner); } catch (Exception exception) { foreignRead = exception; } try { _ = owner.ApplyTemplate(); } catch (Exception exception) { foreignMutation = exception; } }) { IsBackground = true };
thread.Start(); Check(thread.Join(TimeSpan.FromSeconds(5)), "foreign-bounded-join");
Check(foreignRead is null && foreignMutation is InvalidOperationException, "existing-read-and-mutation-thread-policy");

const int warmup = 500;
const int iterations = 10000;
for (var i = 0; i < warmup; i++) GC.KeepAlive(new FrameworkElement());
var allocation = GC.GetAllocatedBytesForCurrentThread(); var started = Stopwatch.GetTimestamp();
for (var i = 0; i < iterations; i++) GC.KeepAlive(new FrameworkElement());
var elementBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
var elementTicks = Stopwatch.GetTimestamp() - started;
var perfRoot = new Border(); var perfOwner = new Control(); var perfTemplate = new ControlTemplate { Factory = _ => perfRoot };
for (var i = 0; i < warmup; i++) { perfOwner.Template = perfTemplate; _ = perfOwner.ApplyTemplate(); perfOwner.Template = null; }
allocation = GC.GetAllocatedBytesForCurrentThread(); started = Stopwatch.GetTimestamp();
for (var i = 0; i < iterations; i++) { perfOwner.Template = perfTemplate; _ = perfOwner.ApplyTemplate(); perfOwner.Template = null; }
var templateBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
var templateTicks = Stopwatch.GetTimestamp() - started;
perfOwner.Template = perfTemplate;
Check(perfOwner.ApplyTemplate(), "measured-getter-real-owner");
for (var i = 0; i < warmup; i++) CostSink.Value = parent(perfRoot);
allocation = GC.GetAllocatedBytesForCurrentThread(); started = Stopwatch.GetTimestamp();
for (var i = 0; i < iterations; i++) CostSink.Value = parent(perfRoot);
var getterBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
var getterTicks = Stopwatch.GetTimestamp() - started;
Check(ReferenceEquals(CostSink.Value, perfOwner), "measured-getter-preserves-owner");
for (var i = 0; i < warmup; i++) CostSink.Value = new byte[4096];
allocation = GC.GetAllocatedBytesForCurrentThread();
for (var i = 0; i < iterations; i++) CostSink.Value = new byte[4096];
var positiveBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
GC.KeepAlive(CostSink.Value);
perfOwner.Template = null;
var assembly = typeof(FrameworkElement).Assembly;
Console.WriteLine(JsonSerializer.Serialize(new { results, singleSlot, iterations, elementBytes, elementBytesPerInstance = (double)elementBytes / iterations, elementTicks, templateBytes, templateBytesPerCycle = (double)templateBytes / iterations, templateTicks, getterBytes, getterBytesPerRead = (double)getterBytes / iterations, getterTicks, positiveBytes, positiveBytesPerAllocation = (double)positiveBytes / iterations, frequency=Stopwatch.Frequency, productPath=assembly.Location, productSha=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) }));
return 0;
void Check(bool condition, string name) { if (!condition) throw new InvalidOperationException(name); results.Add(name); }
sealed class Probe : Control
{
    internal Action? Hook { get; set; }
    public override void OnApplyTemplate() { base.OnApplyTemplate(); Hook?.Invoke(); }
}
sealed class CallbackConverter(Action callback) : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) { callback(); return value; }
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
}
static class Lifetime
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static HeldGraph CreateHeld()
    {
        var part = new Border();
        _ = part.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { RelativeSource = new(RelativeSourceMode.TemplatedParent) });
        var owner = new Control { Template = new ControlTemplate { Factory = _ => part } };
        _ = owner.ApplyTemplate(); owner.Template = null;
        return new(new(owner), part, owner);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Release(HeldGraph graph) => graph.Hold = null;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Collect()
    {
        for (var round = 0; round < 3; round++) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static (WeakReference Owner, Border Part) Create()
    {
        var part = new Border();
        _ = part.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { RelativeSource = new(RelativeSourceMode.TemplatedParent) });
        var owner = new Control { Template = new ControlTemplate { Factory = _ => part } };
        _ = owner.ApplyTemplate(); owner.Template = null;
        return (new(owner), part);
    }
}
sealed class HeldGraph(WeakReference owner, Border part, Control hold)
{
    internal WeakReference Owner { get; } = owner;
    internal Border Part { get; } = part;
    internal Control? Hold { get; set; } = hold;
}
static class CostSink
{
    internal static object? Value { get; set; }
}
