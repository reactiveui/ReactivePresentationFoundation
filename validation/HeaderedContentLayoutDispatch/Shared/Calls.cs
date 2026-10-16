using System;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

// Shared genuine-reference/actualSDK source; no RPF-only tree/factory APIs.
public static class HeaderedContentLayoutCalls
{
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    private static readonly Size Custom = new(17, 19);

    public static int Control() { GC.KeepAlive(new Control()); return 31; }

    public static int ContentForward()
    {
        var child = new Leaf(new(30, 20));
        var owner = new ContentProbe { Content = child };
        Layout(owner);
        return owner.Measures > 0 && owner.Arranges > 0 && child.Measures > 0 && child.Arranges > 0 && owner.DesiredSize == child.Extent ? 31 : 0;
    }

    public static int HeaderedOverrides() => Replacement(new HeaderProbe(false, true));
    public static int HeaderedWithoutHeader() => Replacement(new HeaderProbe(false, false));
    public static int EmptyTemplateOverride() => Replacement(new HeaderProbe(false, true) { Template = new ControlTemplate() });

    public static int HeaderedForward()
    {
        var owner = new HeaderProbe(true, true);
        Layout(owner);
        return owner.Measures > 0 && owner.Arranges > 0 && owner.HeaderLeaf.Measures > 0 && owner.HeaderLeaf.Arranges > 0 &&
            owner.ContentLeaf.Measures > 0 && owner.ContentLeaf.Arranges > 0 && owner.DesiredSize == new Size(30, 32) ? 31 : 0;
    }

    public static int PortableGeometry()
    {
        var header = new Leaf(new(12, 12));
        var child = new Leaf(new(30, 20));
        var owner = new HeaderedContentControl { Header = header, Content = child };
        Layout(owner);
        // Existing portable composed-presenter policy, not a native theme oracle.
        return owner.DesiredSize == new Size(30, 32) && header.Arranges > 0 && child.Arranges > 0 ? 31 : 0;
    }

    public static int Observe()
    {
        var noBase = new HeaderProbe(false, true);
        var forward = new HeaderProbe(true, true);
        var noHeader = new HeaderProbe(false, false);
        var template = new HeaderProbe(false, true) { Template = new ControlTemplate() };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Actual RPF inherited dispatch/composed geometry; native Windows theme/order unverified",
            ownerThread = Environment.CurrentManagedThreadId,
            noBase = Trace(noBase), forward = Trace(forward), noHeader = Trace(noHeader), emptyTemplateNoBase = Trace(template),
        }));
        return 31;
    }

    private static int Replacement(HeaderProbe owner)
    {
        Layout(owner);
        return owner.Measures == 1 && owner.Arranges == 1 && owner.DesiredSize == Custom && owner.RenderSize == Custom ? 31 : 0;
    }
    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static object Trace(HeaderProbe owner)
    {
        owner.Measure(Available);
        var measured = Snapshot(owner);
        owner.Arrange(Final);
        var arranged = Snapshot(owner);
        Layout(owner);
        var cached = Snapshot(owner);
        owner.InvalidateMeasure(); Layout(owner);
        return new { measured, arranged, cached, invalidated = Snapshot(owner) };
    }
    private static object Snapshot(HeaderProbe owner) => new
    {
        owner.Measures, owner.Arranges, owner.HeaderMeasuresAtEntry, owner.DesiredSize, owner.RenderSize, owner.IsMeasureValid, owner.IsArrangeValid,
        headerMeasures = owner.HeaderLeaf.Measures, headerArranges = owner.HeaderLeaf.Arranges,
        contentMeasures = owner.ContentLeaf.Measures, contentArranges = owner.ContentLeaf.Arranges,
        headerParent = VisualTreeHelper.GetParent(owner.HeaderLeaf)?.GetType().FullName,
        contentParent = VisualTreeHelper.GetParent(owner.ContentLeaf)?.GetType().FullName,
    };

    private sealed class ContentProbe : ContentControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint: constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds: arrangeBounds); }
    }
    private sealed class HeaderProbe : HeaderedContentControl
    {
        private readonly bool _forward;
        public HeaderProbe(bool forward, bool header)
        {
            _forward = forward;
            if (header) Header = HeaderLeaf;
            Content = ContentLeaf;
        }
        public Leaf HeaderLeaf { get; } = new(new(12, 12));
        public Leaf ContentLeaf { get; } = new(new(30, 20));
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int HeaderMeasuresAtEntry { get; private set; } = -1;
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            if (Measures == 1) HeaderMeasuresAtEntry = HeaderLeaf.Measures;
            return _forward ? base.MeasureOverride(constraint: constraint) : Custom;
        }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return _forward ? base.ArrangeOverride(arrangeBounds: arrangeBounds) : Custom; }
    }
    private sealed class Leaf(Size extent) : FrameworkElement
    {
        public Size Extent { get; } = extent;
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; return Extent; }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; return finalSize; }
    }
}
