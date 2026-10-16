using System;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

// Shared pure-WPF admission source. No native WPF execution or theme ordering is claimed.
public static class HeaderedLayoutCalls
{
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    private static readonly Size Custom = new(17, 19);

    public static int Control()
    {
        GC.KeepAlive(new Control());
        return 31;
    }

    public static int SelectorOverrides()
    {
        var owner = new SelectorProbe(false);
        Layout(owner);
        return owner.Measures == 1 && owner.Arranges == 1 && owner.DesiredSize == Custom && owner.RenderSize == Custom ? 31 : 0;
    }

    public static int SelectorBase()
    {
        var owner = new SelectorProbe(true);
        var item = new Leaf(new(30, 20));
        owner.Items.Add(item);
        owner.SelectedIndex = 0;
        Layout(owner);
        return owner.Measures > 0 && owner.Arranges > 0 && item.Measures > 0 && item.Arranges > 0 &&
            ReferenceEquals(owner.SelectedItem, item) && owner.DesiredSize == item.Extent ? 31 : 0;
    }

    public static int HeaderedOverrides() => CheckReplacement(new HeaderProbe(false, true));
    public static int HeaderedWithoutHeader() => CheckReplacement(new HeaderProbe(false, false));

    public static int HeaderedForward()
    {
        var owner = new HeaderProbe(true, true);
        Layout(owner);
        return owner.Measures > 0 && owner.Arranges > 0 && owner.HeaderLeaf.Measures > 0 && owner.HeaderLeaf.Arranges > 0 &&
            owner.ItemLeaf.Measures > 0 && owner.ItemLeaf.Arranges > 0 && owner.DesiredSize == new Size(30, 32) ? 31 : 0;
    }

    public static int PortableHeaderGeometry()
    {
        var header = new Leaf(new(12, 12));
        var item = new Leaf(new(30, 20));
        var owner = new HeaderedItemsControl { Header = header };
        owner.Items.Add(item);
        Layout(owner);
        // This is the already-tested portable default policy, not a native theme oracle.
        return owner.DesiredSize == new Size(30, 32) && header.Arranges > 0 && item.Arranges > 0 ? 31 : 0;
    }

    public static int Observe()
    {
        var selectorNoBase = new SelectorProbe(false);
        var selectorBase = new SelectorProbe(true);
        var selectedItem = new Leaf(new(30, 20));
        selectorBase.Items.Add(selectedItem);
        selectorBase.SelectedIndex = 0;
        var noBase = new HeaderProbe(false, true);
        var forward = new HeaderProbe(true, true);
        var noHeader = new HeaderProbe(false, false);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Actual RPF inherited dispatch and portable header geometry; native WPF runtime/theme order unverified",
            ownerThread = Environment.CurrentManagedThreadId,
            selectorNoBase = Trace(selectorNoBase, selectorNoBase, null, null),
            selectorBase = Trace(selectorBase, selectorBase, null, selectedItem),
            selected = ReferenceEquals(selectorBase.SelectedItem, selectedItem),
            headeredNoBase = Trace(noBase, noBase, noBase.HeaderLeaf, noBase.ItemLeaf),
            headeredBase = Trace(forward, forward, forward.HeaderLeaf, forward.ItemLeaf),
            headeredNoHeader = Trace(noHeader, noHeader, null, noHeader.ItemLeaf),
            entry = new { noBase.HeaderMeasuresAtFirstEntry, forwardHeader = forward.HeaderMeasuresAtFirstEntry, noHeader = noHeader.HeaderMeasuresAtFirstEntry },
        }));
        return 31;
    }

    private static int CheckReplacement(HeaderProbe owner)
    {
        Layout(owner);
        return owner.Measures == 1 && owner.Arranges == 1 && owner.DesiredSize == Custom && owner.RenderSize == Custom ? 31 : 0;
    }

    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }

    private static object Trace(FrameworkElement owner, ICounts counts, Leaf? header, Leaf? item)
    {
        owner.Measure(Available);
        var measured = Snapshot(owner, counts, header, item);
        owner.Arrange(Final);
        var arranged = Snapshot(owner, counts, header, item);
        Layout(owner);
        var cached = Snapshot(owner, counts, header, item);
        owner.InvalidateMeasure();
        Layout(owner);
        return new { measured, arranged, cached, invalidated = Snapshot(owner, counts, header, item) };
    }

    private static object Snapshot(FrameworkElement owner, ICounts counts, Leaf? header, Leaf? item) => new
    {
        counts.Measures, counts.Arranges, owner.DesiredSize, owner.RenderSize, owner.IsMeasureValid, owner.IsArrangeValid,
        headerMeasures = header?.Measures, headerArranges = header?.Arranges, itemMeasures = item?.Measures, itemArranges = item?.Arranges,
        headerParent = header is null ? null : VisualTreeHelper.GetParent(header)?.GetType().FullName,
        itemParent = item is null ? null : VisualTreeHelper.GetParent(item)?.GetType().FullName,
    };

    private interface ICounts { int Measures { get; } int Arranges { get; } }

    private sealed class SelectorProbe(bool forward) : Selector, ICounts
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return forward ? base.MeasureOverride(constraint: constraint) : Custom; }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return forward ? base.ArrangeOverride(arrangeBounds: arrangeBounds) : Custom; }
    }

    private sealed class HeaderProbe : HeaderedItemsControl, ICounts
    {
        private readonly bool _forward;
        public HeaderProbe(bool forward, bool hasHeader)
        {
            _forward = forward;
            if (hasHeader) Header = HeaderLeaf;
            Items.Add(ItemLeaf);
        }
        public Leaf HeaderLeaf { get; } = new(new(12, 12));
        public Leaf ItemLeaf { get; } = new(new(30, 20));
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int HeaderMeasuresAtFirstEntry { get; private set; } = -1;
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++;
            if (Measures == 1) HeaderMeasuresAtFirstEntry = HeaderLeaf.Measures;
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
