using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// SAME immutable synchronous actor must be used after any future source change.
// Allocations are exact per physical thread; CPU ticks are diagnostic only.
public static class HeaderedMeasureCalls
{
    private const int Iterations = 1024;
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    private static readonly DependencyProperty Sample = DependencyProperty.Register("HeaderedAdmissionRead", typeof(int), typeof(Control), new PropertyMetadata(7));

    public static int Run()
    {
        var ordinary = new DependencyObject();
        var rows = new List<Row>
        {
            Measure("DO.ctor", Iterations, static () => GC.KeepAlive(new DependencyObject())),
            Measure("DO.GetValue", Iterations, () => GC.KeepAlive(ordinary.GetValue(Sample))),
            Measure("Headered.ctor", Iterations, static () => GC.KeepAlive(new HeaderedItemsControl())),
        };
        var observations = new List<object>();
        foreach (var count in new[] { 0, 1, 16, 256 })
        {
            var coldIterations = count >= 256 ? 4 : 16;
            rows.Add(Measure($"own.cold.{count}", coldIterations, () => Layout(Create(count, false, true)), 2));
            rows.Add(Measure($"generated.cold.{count}", coldIterations, () => Layout(Create(count, true, true)), 2));
            foreach (var generated in new[] { false, true })
            {
                var owner = Create(count, generated, true); Layout(owner); Layout(owner);
                var before = Snapshot(owner);
                var kind = generated ? "generated" : "own";
                rows.Add(Measure($"{kind}.cached.{count}", Iterations, () => Layout(owner)));
                rows.Add(Measure($"{kind}.invalidated.{count}", Iterations, () => Invalidated(owner)));
                observations.Add(new { count, generated, before, after = Snapshot(owner) });
                GC.KeepAlive(owner);
            }
        }
        foreach (var forward in new[] { false, true })
        {
            var owner = Create(1, false, forward);
            owner.Header = null;
            Layout(owner); Layout(owner);
            var kind = forward ? "no-header.base" : "no-header.replace";
            rows.Add(Measure(kind + ".cached", Iterations, () => Layout(owner)));
            rows.Add(Measure(kind + ".invalidated", Iterations, () => Invalidated(owner)));
            observations.Add(new { kind, after = Snapshot(owner) });
            owner.Template = new() { Factory = static _ => new Leaf() };
            Layout(owner); Layout(owner);
            rows.Add(Measure(kind + ".template.cached", Iterations, () => Layout(owner)));
            rows.Add(Measure(kind + ".template.invalidated", Iterations, () => Invalidated(owner)));
            observations.Add(new { kind = kind + ".template", after = Snapshot(owner) });
        }
        rows.Add(Measure("Positive.byte-array", Iterations, static () => GC.KeepAlive(new byte[64])));
        var foreign = Foreign();
        Console.WriteLine(JsonSerializer.Serialize(new { runtime = Environment.Version.ToString(), ownerThread = Environment.CurrentManagedThreadId,
            Stopwatch.Frequency, scope = "Actual fixed.NET10 host; CPU diagnostics, no native theme/ordering claim", rows, observations, foreign,
            cold256MeasuredPerKind = 4, cold256WarmupPerKind = 2 }));
        GC.KeepAlive(ordinary);
        return foreign && rows.All(row => row.OwnerThread == row.CompletedThread) ? 31 : 0;
    }

    private static Probe Create(int count, bool generated, bool forward)
    {
        var owner = new Probe { Forward = forward, Header = new Leaf() };
        if (generated) owner.ItemTemplate = new() { Factory = static _ => new Leaf() };
        for (var index = 0; index < count; index++) owner.Items.Add(generated ? new object() : new Leaf());
        return owner;
    }
    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static void Invalidated(UIElement owner) { owner.InvalidateMeasure(); Layout(owner); }
    private static object Snapshot(Probe owner) => new { owner.Measures, owner.Arranges, owner.DesiredSize, owner.RenderSize,
        owner.IsMeasureValid, owner.IsArrangeValid, items = owner.Items.Count, hosts = owner.VisualChildren.Count };
    private static Row Measure(string name, int iterations, Action operation, int warmup = 32)
    {
        for (var index = 0; index < warmup; index++) operation();
        var thread = Environment.CurrentManagedThreadId;
        var start = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < iterations; index++) operation();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        var ticks = Stopwatch.GetTimestamp() - start;
        return new(name, iterations, warmup, bytes, (double)bytes / iterations, ticks, thread, Environment.CurrentManagedThreadId);
    }
    private static bool Foreign()
    {
        var owner = Create(1, false, true); Layout(owner); Layout(owner);
        var before = (owner.Measures, owner.Arranges);
        var current = Environment.CurrentManagedThreadId;
        var other = 0; var measure = false; var arrange = false;
        Exception? unexpected = null;
        var worker = new Thread(() =>
        {
            other = Environment.CurrentManagedThreadId;
            try { owner.Measure(Available); } catch (InvalidOperationException) { measure = true; } catch (Exception error) { unexpected = error; }
            try { owner.Arrange(Final); } catch (InvalidOperationException) { arrange = true; } catch (Exception error) { unexpected ??= error; }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(10))) throw new TimeoutException("Foreign-thread control did not complete.");
        var unchanged = before == (owner.Measures, owner.Arranges);
        Layout(owner);
        return current != other && measure && arrange && unexpected is null && unchanged && owner.IsMeasureValid && owner.IsArrangeValid;
    }
    private sealed record Row(string Name, int Iterations, int Warmup, long AllocatedBytes, double BytesPerOperation, long ElapsedTicks, int OwnerThread, int CompletedThread);
    private sealed class Probe : HeaderedItemsControl
    {
        public bool Forward { get; set; }
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return Forward ? base.MeasureOverride(constraint: constraint) : new(17, 19); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return Forward ? base.ArrangeOverride(arrangeBounds: arrangeBounds) : new(17, 19); }
    }
    private sealed class Leaf : FrameworkElement
    {
        protected override Size MeasureOverride(Size availableSize) => new(17, 19);
        protected override Size ArrangeOverride(Size finalSize) => finalSize;
    }
}
