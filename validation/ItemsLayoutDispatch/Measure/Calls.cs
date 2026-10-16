using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// Freeze this exact actor before product edits. Every measurement stays on one
// physical owner thread. CPU ticks are diagnostics, not isolated speed evidence.
public static class ItemsMeasureCalls
{
    private const int Iterations = 2048;
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    private static readonly DependencyProperty SampleProperty = DependencyProperty.Register("ItemsLayoutAdmissionRead", typeof(int), typeof(Control), new PropertyMetadata(7));

    public static int Run()
    {
        var ordinary = new DependencyObject();
        var content = new ContentControl { Content = new Leaf() };
        var user = new UserControl { Content = new Leaf() };
        var rows = new List<Row>
        {
            Measure("DO.ctor", Iterations, static () => GC.KeepAlive(new DependencyObject())),
            Measure("DO.GetValue", Iterations, () => GC.KeepAlive(ordinary.GetValue(SampleProperty))),
            Measure("ItemsControl.ctor", Iterations, static () => GC.KeepAlive(new ItemsControl())),
            Measure("ContentControl.ctor", Iterations, static () => GC.KeepAlive(new ContentControl())),
            Measure("UserControl.ctor", Iterations, static () => GC.KeepAlive(new UserControl())),
            Measure("Content.cached", Iterations, () => Layout(content)),
            Measure("Content.invalidated", Iterations, () => Invalidated(content)),
            Measure("User.cached", Iterations, () => Layout(user)),
            Measure("User.invalidated", Iterations, () => Invalidated(user)),
        };
        var observations = new List<object>();
        foreach (var count in new[] { 0, 1, 16, 256 })
        {
            // At256: only4 measured cold trees+2warmup per presentation kind.
            // At0/1/16:32measured+2warmup. Never construct10k large trees.
            var coldIterations = count >= 256 ? 4 : 32;
            rows.Add(Measure($"own.cold.{count}", coldIterations, () => Layout(Create(count, false)), 2));
            rows.Add(Measure($"generated.cold.{count}", coldIterations, () => Layout(Create(count, true)), 2));
            foreach (var generated in new[] { false, true })
            {
                var owner = Create(count, generated);
                Layout(owner); Layout(owner);
                var kind = generated ? "generated" : "own";
                var before = new { owner.Measures, owner.Arranges, owner.IsMeasureValid, owner.IsArrangeValid };
                rows.Add(Measure($"{kind}.cached.{count}", Iterations, () => Layout(owner)));
                rows.Add(Measure($"{kind}.invalidated.{count}", Iterations, () => Invalidated(owner)));
                observations.Add(new { count, generated, before, after = new { owner.Measures, owner.Arranges, owner.IsMeasureValid, owner.IsArrangeValid },
                    actualItems = owner.Items.Count, actualHostChildren = owner.VisualChildren[0].VisualChildren.Count });
                GC.KeepAlive(owner);
            }
        }
        var presentation = Create(16, true);
        var firstTemplate = presentation.ItemTemplate;
        var secondTemplate = new DataTemplate { Factory = static _ => new Leaf() };
        var changeIndex = 0;
        rows.Add(Measure("generated.presentation-change.16", 8, () =>
        {
            presentation.ItemTemplate = (changeIndex++ & 1) == 0 ? secondTemplate : firstTemplate;
            Layout(presentation);
        }, 2));
        rows.Add(Measure("Positive.byte-array", Iterations, static () => GC.KeepAlive(new byte[64])));
        var foreign = ForeignThread();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Frozen RPF allocation actor; actual.NET10 fixed host; CPU diagnostics only; no template/ItemsPresenter/native completeness claim",
            ownerThread = Environment.CurrentManagedThreadId, runtime = Environment.Version.ToString(), Stopwatch.Frequency,
            rows, observations, foreign, coldLargeMeasuredTreesPerKind = 4, coldLargeWarmupTreesPerKind = 2,
        }));
        GC.KeepAlive(ordinary); GC.KeepAlive(content); GC.KeepAlive(user); GC.KeepAlive(presentation);
        return rows.All(row => row.OwnerThread == row.CompletedThread) && foreign.Passed ? 31 : 0;
    }

    private static Probe Create(int count, bool generated)
    {
        var owner = new Probe();
        if (generated) owner.ItemTemplate = new() { Factory = static _ => new Leaf() };
        for (var index = 0; index < count; index++) owner.Items.Add(generated ? new object() : new Leaf());
        return owner;
    }
    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static void Invalidated(UIElement owner) { owner.InvalidateMeasure(); Layout(owner); }
    private static Row Measure(string name, int iterations, Action operation, int warmup = 32)
    {
        for (var index = 0; index < warmup; index++) operation();
        var thread = Environment.CurrentManagedThreadId;
        var start = Stopwatch.GetTimestamp();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < iterations; index++) operation();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var elapsed = Stopwatch.GetTimestamp() - start;
        return new(name, iterations, warmup, allocated, (double)allocated / iterations, elapsed, thread, Environment.CurrentManagedThreadId);
    }
    private static ForeignResult ForeignThread()
    {
        var owner = Create(1, false); Layout(owner); Layout(owner);
        var thread = Environment.CurrentManagedThreadId;
        var foreignThread = 0;
        var measureRejected = false; var arrangeRejected = false;
        Exception? unexpected = null;
        var before = (owner.Measures, owner.Arranges);
        var worker = new Thread(() =>
        {
            foreignThread = Environment.CurrentManagedThreadId;
            try { owner.Measure(Available); } catch (InvalidOperationException) { measureRejected = true; } catch (Exception error) { unexpected = error; }
            try { owner.Arrange(Final); } catch (InvalidOperationException) { arrangeRejected = true; } catch (Exception error) { unexpected ??= error; }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(10));
        if (!joined) throw new TimeoutException("Physical foreign-thread control did not complete.");
        var unchanged = before == (owner.Measures, owner.Arranges);
        Layout(owner);
        return new(thread != foreignThread && measureRejected && arrangeRejected && unexpected is null && unchanged && owner.IsMeasureValid && owner.IsArrangeValid,
            thread, foreignThread, measureRejected, arrangeRejected, unchanged, unexpected?.GetType().FullName, owner.Measures, owner.Arranges);
    }
    private sealed record Row(string Name, int Iterations, int Warmup, long AllocatedBytes, double BytesPerOperation, long ElapsedTicks, int OwnerThread, int CompletedThread);
    private sealed record ForeignResult(bool Passed, int OwnerThread, int WorkerThread, bool MeasureRejected, bool ArrangeRejected, bool UnchangedByForeignThread, string? Unexpected, int RecoveredMeasures, int RecoveredArranges);
    private sealed class Probe : ItemsControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds); }
    }
    private sealed class Leaf : FrameworkElement
    {
        protected override Size MeasureOverride(Size availableSize) => new(17, 19);
        protected override Size ArrangeOverride(Size finalSize) => finalSize;
    }
}
