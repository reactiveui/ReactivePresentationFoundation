using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// Freeze before product changes and replay this SAME synchronous actor afterward.
// Scalar header/content owners only; no constructor-heavy item-tree benchmark.
public static class HeaderedContentMeasureCalls
{
    private const int Iterations = 512;
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    private static readonly DependencyProperty Sample = DependencyProperty.Register("HeaderedContentAdmissionRead", typeof(int), typeof(Control), new PropertyMetadata(7));
    public static int Run()
    {
        var ordinary = new DependencyObject();
        var rows = new List<Row>
        {
            Measure("DO.ctor", Iterations, static () => GC.KeepAlive(new DependencyObject())),
            Measure("DO.GetValue", Iterations, () => GC.KeepAlive(ordinary.GetValue(Sample))),
            Measure("HeaderedContent.ctor", Iterations, static () => GC.KeepAlive(new HeaderedContentControl())),
        };
        var observations = new List<object>();
        foreach (var forward in new[] { false, true })
        {
            foreach (var header in new[] { false, true })
            {
                foreach (var content in new[] { false, true })
                {
                    var owner = Create(forward, header, content, false); Layout(owner); Layout(owner);
                    var name = $"{(forward ? "base" : "replace")}.header{header}.content{content}";
                    var before = Snapshot(owner);
                    rows.Add(Measure(name + ".cached", Iterations, () => Layout(owner)));
                    rows.Add(Measure(name + ".invalidated", Iterations, () => Invalidated(owner)));
                    observations.Add(new { name, before, after = Snapshot(owner) });
                }
            }
            var templated = Create(forward, true, true, false);
            templated.Template = new() { Factory = static _ => new Leaf() };
            Layout(templated); Layout(templated);
            var mode = forward ? "base" : "replace";
            rows.Add(Measure(mode + ".template.cached", Iterations, () => Layout(templated)));
            rows.Add(Measure(mode + ".template.invalidated", Iterations, () => Invalidated(templated)));
            observations.Add(new { name = mode + ".template", after = Snapshot(templated) });
            var data = Create(forward, true, true, true); Layout(data); Layout(data);
            rows.Add(Measure(mode + ".data.cached", Iterations, () => Layout(data)));
            rows.Add(Measure(mode + ".data.invalidated", Iterations, () => Invalidated(data)));
            observations.Add(new { name = mode + ".data", after = Snapshot(data) });
            rows.Add(Measure(mode + ".own.cold", 16, () => Layout(Create(forward, true, true, false)), 2));
            rows.Add(Measure(mode + ".data.cold", 16, () => Layout(Create(forward, true, true, true)), 2));
        }
        rows.Add(Measure("Positive.byte-array", Iterations, static () => GC.KeepAlive(new byte[64])));
        var foreign = Foreign();
        Console.WriteLine(JsonSerializer.Serialize(new { runtime = Environment.Version.ToString(), ownerThread = Environment.CurrentManagedThreadId, Stopwatch.Frequency,
            scope = "SAME fixed.NET10 private host, exact synchronous allocations; CPU diagnostics only, no native-policy inference", rows, observations, foreign }));
        GC.KeepAlive(ordinary);
        return foreign.Passed && rows.All(row => row.OwnerThread == row.CompletedThread) ? 31 : 0;
    }
    private static Probe Create(bool forward, bool header, bool content, bool data)
    {
        var owner = new Probe { Forward = forward, Header = header ? new Leaf() : null };
        if (data) owner.ContentTemplate = new() { Factory = static _ => new Leaf() };
        owner.Content = content ? data ? new object() : new Leaf() : null;
        return owner;
    }
    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static void Invalidated(UIElement owner) { owner.InvalidateMeasure(); Layout(owner); }
    private static object Snapshot(Probe owner) => new { owner.Measures, owner.Arranges, owner.DesiredSize, owner.RenderSize, owner.IsMeasureValid, owner.IsArrangeValid, hosts = owner.VisualChildren.Count };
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
    private static ForeignResult Foreign()
    {
        var owner = Create(true, true, true, false); Layout(owner); Layout(owner);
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
        return new(current != other && measure && arrange && unexpected is null && unchanged && owner.IsMeasureValid && owner.IsArrangeValid,
            current, other, measure, arrange, unchanged, unexpected?.GetType().FullName);
    }
    private sealed record Row(string Name, int Iterations, int Warmup, long AllocatedBytes, double BytesPerOperation, long ElapsedTicks, int OwnerThread, int CompletedThread);
    private sealed record ForeignResult(bool Passed, int OwnerThread, int WorkerThread, bool MeasureRejected, bool ArrangeRejected, bool Unchanged, string? Unexpected);
    private sealed class Probe : HeaderedContentControl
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
