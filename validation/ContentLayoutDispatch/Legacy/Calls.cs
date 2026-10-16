using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// RPF-only extension control, never presented as valid WPF source.
public static class LegacyCalls
{
    public static int Run()
    {
        var child = new Leaf();
        var value = new Probe { Content = child };
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF-only retained open Core forwarding", value.Measures, value.Arranges, value.DesiredSize, value.RenderSize, leafMeasures = child.Measures, leafArranges = child.Arranges }));
        return value.Measures > 0 && value.Arranges > 0 && child.Measures > 0 && child.Arranges > 0 ? 31 : 0;
    }

    public static int ForeignThreadControl()
    {
        var value = new Probe { Content = new Leaf() };
        var ownerThread = Environment.CurrentManagedThreadId;
        var workerThread = 0;
        var measureRejected = false;
        var arrangeRejected = false;
        Exception? unexpected = null;
        var worker = new Thread(() =>
        {
            workerThread = Environment.CurrentManagedThreadId;
            try { value.Measure(new Size(100, 80)); }
            catch (InvalidOperationException) { measureRejected = true; }
            catch (Exception failure) { unexpected = failure; }
            try { value.Arrange(new Rect(2, 3, 100, 80)); }
            catch (InvalidOperationException) { arrangeRejected = true; }
            catch (Exception failure) { unexpected ??= failure; }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(10));
        var beforeRecovery = new { value.Measures, value.Arranges };
        if (!joined) throw new TimeoutException("Dedicated foreign-thread control did not complete.");
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        Console.WriteLine(JsonSerializer.Serialize(new { ownerThread, workerThread, joined, measureRejected, arrangeRejected, unexpected = unexpected?.GetType().FullName, beforeRecovery, afterRecovery = new { value.Measures, value.Arranges } }));
        return ownerThread != workerThread && measureRejected && arrangeRejected && unexpected is null && beforeRecovery.Measures == 0 && beforeRecovery.Arranges == 0 && value.Measures > 0 && value.Arranges > 0 ? 31 : 0;
    }

    private sealed class Probe : ContentControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureCore(Size availableSize) { Measures++; return base.MeasureCore(availableSize); }
        protected override void ArrangeCore(Size finalSize) { Arranges++; base.ArrangeCore(finalSize); }
    }

    private sealed class Leaf : FrameworkElement
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; return finalSize; }
    }
}
