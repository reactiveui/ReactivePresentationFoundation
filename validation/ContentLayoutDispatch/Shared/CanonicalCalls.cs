using System;
using System.Windows;
using System.Windows.Controls;
using System.Text.Json;

// Admission source only: compile unchanged once against public WPF references and
// once through the actual RPF SDK. No native WPF execution has been performed.
public static class CanonicalLayoutCalls
{
    public static int Control()
    {
        GC.KeepAlive(new System.Windows.Controls.Control());
        return 31;
    }

    public static int Observe()
    {
        var contentLeaf = new Leaf();
        var userLeaf = new Leaf();
        var itemLeaf = new Leaf();
        var items = new ForwardItemsProbe();
        items.Items.Add(itemLeaf);
        var observations = new object[]
        {
            Trace("ContentControl.NoBase", new ContentProbe(), null),
            Trace("UserControl.NoBase", new UserProbe(), null),
            Trace("ItemsControl.NoBase", new ItemsProbe(), null),
            Trace("ContentControl.Base", new ForwardContentProbe { Content = contentLeaf }, contentLeaf),
            Trace("UserControl.Base", new ForwardUserProbe { Content = userLeaf }, userLeaf),
            Trace("ItemsControl.Base", items, itemLeaf),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Observed RPF layout histories; native WPF runtime unavailable", ownerThread = Environment.CurrentManagedThreadId, observations }));
        return 31;
    }

    private static object Trace(string name, FrameworkElement value, Leaf? leaf)
    {
        value.Measure(new Size(100, 80));
        var measured = Snapshot(value, leaf);
        value.Arrange(new Rect(2, 3, 100, 80));
        var arranged = Snapshot(value, leaf);
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        var cached = Snapshot(value, leaf);
        value.InvalidateMeasure();
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        return new { name, measured, arranged, cached, invalidated = Snapshot(value, leaf) };
    }

    private static object Snapshot(FrameworkElement value, Leaf? leaf) => new
    {
        measures = ((ICounts)value).Measures,
        arranges = ((ICounts)value).Arranges,
        desired = value.DesiredSize,
        rendered = value.RenderSize,
        value.IsMeasureValid,
        value.IsArrangeValid,
        leafMeasures = leaf?.Measures,
        leafArranges = leaf?.Arranges,
    };

    public static int ContentControlOverrides() => Run(new ContentProbe());
    public static int UserControlOverrides() => Run(new UserProbe());
    public static int ItemsControlOverrides() => Run(new ItemsProbe());

    public static int ForwardContent() => RunForward(new ForwardContentProbe(), new Leaf());
    public static int ForwardUser() => RunForward(new ForwardUserProbe(), new Leaf());

    public static int ForwardItems()
    {
        var leaf = new Leaf();
        var probe = new ForwardItemsProbe();
        probe.Items.Add(leaf);
        probe.Measure(new Size(100, 80));
        probe.Arrange(new Rect(2, 3, 100, 80));
        return probe.Measures > 0 && probe.Arranges > 0 && leaf.Measures > 0 && leaf.Arranges > 0 ? 31 : 0;
    }

    private static int Run(FrameworkElement value)
    {
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        return value is ICounts { Measures: 1, Arranges: 1 } &&
            value.DesiredSize == new Size(17, 19) && value.RenderSize == new Size(17, 19) ? 31 : 0;
    }

    private static int RunForward(ContentControl value, Leaf leaf)
    {
        value.Content = leaf;
        value.Measure(new Size(100, 80));
        value.Arrange(new Rect(2, 3, 100, 80));
        // Attachment can invalidate the first measurement. Freeze actual counts
        // and geometry separately; this marker requires real forwarding work.
        return value is ICounts { Measures: > 0, Arranges: > 0 } && leaf.Measures > 0 && leaf.Arranges > 0 ? 31 : 0;
    }

    private interface ICounts
    {
        int Measures { get; }
        int Arranges { get; }
    }

    private sealed class Leaf : FrameworkElement
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; return finalSize; }
    }

    private sealed class ContentProbe : ContentControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return new Size(17, 19); }
    }

    private sealed class UserProbe : UserControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return new Size(17, 19); }
    }

    private sealed class ItemsProbe : ItemsControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return new Size(17, 19); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return new Size(17, 19); }
    }

    private sealed class ForwardContentProbe : ContentControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint: constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds: arrangeBounds); }
    }

    private sealed class ForwardUserProbe : UserControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint: constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds: arrangeBounds); }
    }

    private sealed class ForwardItemsProbe : ItemsControl, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint: constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds: arrangeBounds); }
    }
}
