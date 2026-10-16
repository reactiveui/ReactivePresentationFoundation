using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// RPF-only allocation observer: template construction uses the existing Factory
// extension. The same compiled actor is retained for all future comparisons.
public static class ContentMeasure
{
    private const int Iterations = 4096;
    private const int ColdIterations = 256;
    private static readonly DependencyProperty SampleProperty = DependencyProperty.Register("ContentAdmissionRead", typeof(int), typeof(Control), new PropertyMetadata(7));

    public static int Run()
    {
        var ordinary = new DependencyObject();
        var content = new ContentControl { Content = new Leaf() };
        var user = new UserControl { Content = new Leaf() };
        var derived = new DerivedUser { Content = new Leaf() };
        var factoryCalls = 0;
        var child = new Leaf();
        var template = new ContentControl
        {
            Template = new ControlTemplate { Factory = _ => { factoryCalls++; return child; } },
        };
        var rows = new[]
        {
            Measure("DO.ctor", Iterations, static () => GC.KeepAlive(new DependencyObject())),
            Measure("DO.GetValue", Iterations, () => GC.KeepAlive(ordinary.GetValue(SampleProperty))),
            Measure("ContentControl.ctor", Iterations, static () => GC.KeepAlive(new ContentControl())),
            Measure("UserControl.ctor", Iterations, static () => GC.KeepAlive(new UserControl())),
            Measure("ItemsControl.ctor", Iterations, static () => GC.KeepAlive(new ItemsControl())),
            Measure("Content.cold-including-owner-and-leaf", ColdIterations, static () => Layout(new ContentControl { Content = new Leaf() })),
            Measure("Content.cached", Iterations, () => Layout(content)),
            Measure("Content.invalidated", Iterations, () => InvalidateAndLayout(content)),
            Measure("User.cached", Iterations, () => Layout(user)),
            Measure("User.invalidated", Iterations, () => InvalidateAndLayout(user)),
            Measure("DerivedUser.cached", Iterations, () => Layout(derived)),
            Measure("DerivedUser.invalidated", Iterations, () => InvalidateAndLayout(derived)),
            Measure("Template.cached", Iterations, () => Layout(template)),
            Measure("Template.invalidated", Iterations, () => InvalidateAndLayout(template)),
            Measure("Positive.byte-array", Iterations, static () => GC.KeepAlive(new byte[64])),
        };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            ownerThread = Environment.CurrentManagedThreadId,
            runtimeVersion = Environment.Version.ToString(),
            stopwatchFrequency = Stopwatch.Frequency,
            rows,
            derived = new { derived.Measures, derived.Arranges, derived.DesiredSize, derived.RenderSize },
            template = new { factoryCalls, child.Measures, child.Arranges, child.DesiredSize, child.RenderSize },
            scope = "Synchronous RPF-only owner-thread allocation/CPU diagnostic; canonical callback work is missing before repair, so timing is not an optimization claim.",
        }));
        return 31;
    }

    private static object Measure(string name, int iterations, Action operation)
    {
        for (var index = 0; index < ColdIterations; index++) operation();
        var ownerThread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = 0; index < iterations; index++) operation();
        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, iterations, allocatedBytes = allocated, bytesPerOperation = (double)allocated / iterations, elapsedTicks = elapsed, ownerThread, completedThread = Environment.CurrentManagedThreadId };
    }

    private static void Layout(FrameworkElement value)
    {
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
    }

    private static void InvalidateAndLayout(FrameworkElement value)
    {
        value.InvalidateMeasure();
        Layout(value);
    }

    private sealed class DerivedUser : UserControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds); }
    }

    private sealed class Leaf : FrameworkElement
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; return finalSize; }
    }
}
