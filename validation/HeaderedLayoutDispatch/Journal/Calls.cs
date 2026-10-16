using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// Finite RPF-only BEFORE journal. Factory, VisualChildren, VisualParent and Bounds
// are portable extensions; no native theme/tree/callback ordering is inferred.
public static class HeaderedBeforeCalls
{
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);

    public static int Run()
    {
        var rows = new[]
        {
            Case("default-forward", () => Default(true)),
            Case("default-no-base", () => Default(false)),
            Case("template-forward", () => Template(true)),
            Case("template-no-base", () => Template(false)),
            Case("canonical-replaces-header-before-base", ReplaceHeaderAtEntry),
            Case("canonical-clears-template-before-base", ClearTemplateAtEntry),
            Case("header-measure-replaces-template", HeaderMeasureReentry),
            Case("header-selector-replaces-header", SelectorReentry),
            Case("header-detach-restores-defaults", () => DetachReentry(false)),
            Case("header-detach-restores-then-throws", () => DetachReentry(true)),
            Case("legacy-core-forwards", Legacy),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF-only finite observations, no native callback/order claim", runtime = Environment.Version.ToString(), ownerThread = Environment.CurrentManagedThreadId, rows }));
        return rows.All(row => row.Unexpected is null) ? 31 : 0;
    }

    private static object Default(bool forward)
    {
        var owner = Create(forward);
        owner.Measure(Available);
        var measured = Snapshot(owner);
        owner.Arrange(Final);
        var arranged = Snapshot(owner);
        Layout(owner);
        var cached = Snapshot(owner);
        owner.InvalidateMeasure(); Layout(owner);
        return new { measured, arranged, cached, invalidated = Snapshot(owner), owner.History };
    }

    private static object Template(bool forward)
    {
        var owner = Create(forward);
        var root = new Leaf("template", owner.History, new(23, 25));
        owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("template-factory"); return root; } };
        var before = Snapshot(owner);
        Layout(owner);
        var first = Snapshot(owner);
        Layout(owner);
        var cached = Snapshot(owner);
        owner.Template = null;
        Layout(owner); Layout(owner);
        return new { before, first, cached, restored = Snapshot(owner), template = LeafSnapshot(root), owner.History };
    }

    private static object ReplaceHeaderAtEntry()
    {
        var owner = Create(true);
        var original = owner.HeaderLeaf;
        var replacement = new Leaf("replacement", owner.History, new(7, 9));
        owner.AtMeasure = () => owner.Header = replacement;
        Layout(owner);
        var first = Snapshot(owner);
        Layout(owner);
        return new { first, converged = Snapshot(owner), oldHeader = LeafSnapshot(original), replacement = LeafSnapshot(replacement), owner.History };
    }

    private static object ClearTemplateAtEntry()
    {
        var owner = Create(true);
        var root = new Leaf("template", owner.History, new(23, 25));
        owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("template-factory"); return root; } };
        owner.AtMeasure = () => owner.Template = null;
        Layout(owner); Layout(owner);
        return new { snapshot = Snapshot(owner), root = LeafSnapshot(root), owner.History };
    }

    private static object HeaderMeasureReentry()
    {
        var owner = Create(true);
        var root = new Leaf("nested-template", owner.History, new(23, 25));
        owner.HeaderLeaf.AtMeasure = () => owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("nested-template-factory"); return root; } };
        owner.Measure(Available);
        var measured = Snapshot(owner);
        owner.Arrange(Final);
        var arranged = Snapshot(owner);
        Layout(owner);
        return new { measured, arranged, later = Snapshot(owner), root = LeafSnapshot(root), owner.History };
    }

    private static object SelectorReentry()
    {
        var owner = Create(true);
        var replacement = new Leaf("replacement", owner.History, new(7, 9));
        var obsolete = new Leaf("obsolete", owner.History, new(11, 13));
        var calls = 0;
        owner.HeaderTemplateSelector = new Selector((_, _) =>
        {
            calls++; owner.History.Add("header-selector");
            if (calls == 1) owner.Header = replacement;
            return new() { Factory = _ => obsolete };
        });
        Layout(owner); Layout(owner);
        return new { calls, snapshot = Snapshot(owner), replacement = LeafSnapshot(replacement), obsolete = LeafSnapshot(obsolete), owner.History };
    }

    private static object DetachReentry(bool throws)
    {
        var owner = Create(true);
        owner.DataContext = "owner-context";
        Layout(owner); Layout(owner);
        var presenter = (ContentControl)owner.HeaderLeaf.VisualParent!;
        var original = owner.HeaderLeaf;
        var replacement = new Leaf("replacement", owner.History, new(7, 9));
        var failure = new InvalidOperationException("original header detach failure");
        var entered = false;
        presenter.DataContextChanged += (_, _) =>
        {
            if (entered || presenter.VisualParent is not null) return;
            entered = true; owner.History.Add("header-detached");
            owner.Template = null;
            owner.Header = replacement;
            if (throws) throw failure;
        };
        Exception? caught = null;
        try { owner.Template = new() { Factory = static _ => new Border() }; }
        catch (Exception error) { caught = error; }
        var mutation = Snapshot(owner);
        Layout(owner); Layout(owner);
        return new { entered, sameFirstException = ReferenceEquals(caught, failure), error = caught?.GetType().FullName,
            mutation, later = Snapshot(owner), oldHeader = LeafSnapshot(original), replacement = LeafSnapshot(replacement), owner.History };
    }

    private static object Legacy()
    {
        var owner = new LegacyProbe();
        owner.Header = new Leaf("header", owner.History, new(12, 12));
        owner.Items.Add(new Leaf("item", owner.History, new(30, 20)));
        Layout(owner); Layout(owner);
        return new { owner.CoreMeasures, owner.CoreArranges, snapshot = Snapshot(owner), owner.History };
    }

    private static Probe Create(bool forward)
    {
        var owner = new Probe { Forward = forward };
        owner.HeaderLeaf = new("header", owner.History, new(12, 12));
        owner.ItemLeaf = new("item", owner.History, new(30, 20));
        owner.Header = owner.HeaderLeaf; owner.Items.Add(owner.ItemLeaf);
        return owner;
    }

    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static object Snapshot(Probe owner) => new
    {
        owner.Measures, owner.Arranges, owner.Factories, owner.DesiredSize, owner.RenderSize, owner.Bounds, owner.IsMeasureValid, owner.IsArrangeValid,
        templatePresent = owner.Template is not null, header = owner.Header is Leaf leaf ? leaf.Label : owner.Header?.GetType().Name,
        hosts = owner.VisualChildren.Select(child => new { type = child.GetType().Name, attached = ReferenceEquals(child.VisualParent, owner),
            size = child is FrameworkElement element ? element.RenderSize : new Size(), bounds = child is FrameworkElement frame ? frame.Bounds : new Rect() }).ToArray(),
        headerLeaf = owner.HeaderLeaf is null ? null : LeafSnapshot(owner.HeaderLeaf), itemLeaf = owner.ItemLeaf is null ? null : LeafSnapshot(owner.ItemLeaf),
    };
    private static object LeafSnapshot(Leaf leaf) => new { leaf.Label, leaf.Measures, leaf.Arranges, leaf.DesiredSize, leaf.RenderSize, leaf.Bounds, parent = leaf.VisualParent?.GetType().Name };
    private static Row Case(string name, Func<object> run)
    {
        try { return new(name, run(), null); }
        catch (Exception error) { return new(name, null, new { type = error.GetType().FullName, error.Message, error.StackTrace }); }
    }
    private sealed record Row(string Name, object? Observation, object? Unexpected);
    private class Probe : HeaderedItemsControl
    {
        public List<string> History { get; } = [];
        public bool Forward { get; set; } = true;
        public Leaf HeaderLeaf { get; set; } = new("unset-header", [], new());
        public Leaf ItemLeaf { get; set; } = new("unset-item", [], new());
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int Factories { get; set; }
        public Action? AtMeasure { get; set; }
        protected override Size MeasureOverride(Size constraint)
        {
            Measures++; History.Add("owner-measure");
            var action = AtMeasure; AtMeasure = null; action?.Invoke();
            return Forward ? base.MeasureOverride(constraint: constraint) : new(17, 19);
        }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; History.Add("owner-arrange"); return Forward ? base.ArrangeOverride(arrangeBounds: arrangeBounds) : new(17, 19); }
    }
    private sealed class LegacyProbe : Probe
    {
        public int CoreMeasures { get; private set; }
        public int CoreArranges { get; private set; }
        protected override Size MeasureCore(Size availableSize) { CoreMeasures++; History.Add("legacy-measure"); return base.MeasureCore(availableSize); }
        protected override void ArrangeCore(Size finalSize) { CoreArranges++; History.Add("legacy-arrange"); base.ArrangeCore(finalSize); }
    }
    private sealed class Leaf(string name, List<string> history, Size extent) : FrameworkElement
    {
        public string Label { get; } = name;
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public Action? AtMeasure { get; set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; history.Add("leaf-measure:" + Label); var action = AtMeasure; AtMeasure = null; action?.Invoke(); return extent; }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; history.Add("leaf-arrange:" + Label); return finalSize; }
    }
    private sealed class Selector(Func<object?, DependencyObject, DataTemplate?> select) : DataTemplateSelector
    {
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container) => select(item, container);
    }
}
