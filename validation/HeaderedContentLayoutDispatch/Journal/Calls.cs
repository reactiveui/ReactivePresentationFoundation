using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// RPF-only finite BEFORE journal: Factory/VisualChildren/Bounds are extensions.
// Observations do not establish native WPF theme order or a stale-write policy.
public static class HeaderedContentBeforeCalls
{
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);
    public static int Run()
    {
        var rows = new[]
        {
            Case("default-forward", () => Default(true)), Case("default-no-base", () => Default(false)),
            Case("template-forward", () => Template(true)), Case("template-no-base", () => Template(false)),
            Case("canonical-replaces-header-content", ReplaceAtEntry), Case("canonical-clears-template", ClearAtEntry),
            Case("header-selector-reentry", SelectorReentry), Case("header-formatter-reentry", FormatterReentry),
            Case("header-detach-restores-current", () => Detach(false)), Case("header-detach-restores-then-throws", () => Detach(true)),
            Case("content-factory-replaces-current", () => ContentFactory(false)), Case("content-factory-replaces-then-throws", () => ContentFactory(true)),
            Case("header-measure-installs-template", MeasureReentry), Case("legacy-core-forwards", Legacy),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF-only raw BEFORE observations; no native ordering or speculative fence", runtime = Environment.Version.ToString(), ownerThread = Environment.CurrentManagedThreadId, rows }));
        return rows.All(row => row.Unexpected is null) ? 31 : 0;
    }
    private static object Default(bool forward)
    {
        var owner = Create(forward);
        owner.Measure(Available); var measured = Snapshot(owner);
        owner.Arrange(Final); var arranged = Snapshot(owner);
        Layout(owner); var cached = Snapshot(owner);
        owner.InvalidateMeasure(); Layout(owner);
        return new { measured, arranged, cached, invalidated = Snapshot(owner), owner.History };
    }
    private static object Template(bool forward)
    {
        var owner = Create(forward);
        var root = new Leaf("template", new(23, 25), owner.History);
        owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("template-factory"); return root; } };
        Layout(owner); var first = Snapshot(owner);
        Layout(owner); var cached = Snapshot(owner);
        owner.Template = null; Layout(owner); Layout(owner);
        return new { first, cached, restored = Snapshot(owner), root = LeafSnapshot(root), owner.History };
    }
    private static object ReplaceAtEntry()
    {
        var owner = Create(true);
        var header = new Leaf("new-header", new(7, 9), owner.History);
        var content = new Leaf("new-content", new(21, 22), owner.History);
        owner.MeasureEntry = () => { owner.Header = header; owner.Content = content; };
        Layout(owner); Layout(owner);
        return new { snapshot = Snapshot(owner), header = LeafSnapshot(header), content = LeafSnapshot(content), owner.History };
    }
    private static object ClearAtEntry()
    {
        var owner = Create(true);
        var root = new Leaf("template", new(23, 25), owner.History);
        owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("template-factory"); return root; } };
        owner.MeasureEntry = () => owner.Template = null;
        Layout(owner); Layout(owner);
        return new { snapshot = Snapshot(owner), root = LeafSnapshot(root), owner.History };
    }
    private static object SelectorReentry()
    {
        var owner = Create(true);
        var current = new Leaf("current-header", new(7, 9), owner.History);
        var outerCandidate = new Leaf("outer-candidate", new(11, 13), owner.History);
        var outerTemplate = new DataTemplate { Factory = _ => outerCandidate };
        var calls = 0;
        owner.HeaderTemplateSelector = new Selector((_, _) =>
        {
            calls++; owner.History.Add("header-selector:" + calls);
            if (calls != 1) return null;
            owner.Header = current;
            return outerTemplate;
        });
        var mutation = Snapshot(owner);
        Layout(owner); Layout(owner);
        return new { calls, mutation, later = Snapshot(owner), current = LeafSnapshot(current), outerCandidate = LeafSnapshot(outerCandidate),
            outerTemplateSelected = ReferenceEquals(owner.HeaderHost.ContentTemplate, outerTemplate), owner.History };
    }
    private static object FormatterReentry()
    {
        var owner = Create(true);
        var current = new Leaf("current-header", new(7, 9), owner.History);
        owner.HeaderStringFormat = "H:{0}";
        var data = new FormattingHeader(() => { owner.History.Add("header-format"); owner.Header = current; });
        owner.Header = data;
        // Inspect representation WITHOUT requiring a text-measurer service.
        var mutation = Snapshot(owner);
        var representationMatchesHeader = ReferenceEquals(owner.HeaderHost.Content, owner.Header);
        owner.HeaderStringFormat = null;
        owner.Header = null;
        owner.Header = current;
        Layout(owner); Layout(owner);
        return new { mutation, representationMatchesHeader, explicitlyRewritten = Snapshot(owner), current = LeafSnapshot(current), owner.History };
    }
    private static object Detach(bool throws)
    {
        var owner = Create(true); owner.DataContext = "owner-context"; Layout(owner); Layout(owner);
        var header = new Leaf("new-header", new(7, 9), owner.History);
        var content = new Leaf("new-content", new(21, 22), owner.History);
        var failure = new InvalidOperationException("original header detach failure");
        var entered = false;
        owner.HeaderHost.DataContextChanged += (_, _) =>
        {
            if (entered || owner.HeaderHost.VisualParent is not null) return;
            entered = true; owner.History.Add("header-detached");
            owner.Template = null; owner.Header = header; owner.Content = content;
            if (throws) throw failure;
        };
        Exception? caught = null;
        try { owner.Template = new() { Factory = static _ => new Border() }; }
        catch (Exception error) { caught = error; }
        var mutation = Snapshot(owner);
        Layout(owner); var first = Snapshot(owner); Layout(owner);
        return new { entered, sameFirstException = ReferenceEquals(caught, failure), error = caught?.GetType().FullName,
            mutation, first, later = Snapshot(owner), header = LeafSnapshot(header), content = LeafSnapshot(content), owner.History };
    }
    private static object ContentFactory(bool throws)
    {
        var owner = Create(true);
        var current = new Leaf("current-content", new(21, 22), owner.History);
        var outerCandidate = new Leaf("outer-content", new(11, 13), owner.History);
        var failure = new InvalidOperationException("original content factory failure");
        var calls = 0;
        owner.Content = new object();
        owner.ContentTemplate = new()
        {
            Factory = _ =>
            {
                calls++; owner.History.Add("content-factory");
                owner.ContentTemplate = null; owner.Content = current;
                if (throws) throw failure;
                return outerCandidate;
            },
        };
        Exception? caught = null;
        try { owner.Measure(Available); } catch (Exception error) { caught = error; }
        var first = Snapshot(owner);
        Layout(owner); Layout(owner);
        return new { calls, sameFirstException = ReferenceEquals(caught, failure), error = caught?.GetType().FullName,
            first, later = Snapshot(owner), current = LeafSnapshot(current), outerCandidate = LeafSnapshot(outerCandidate), owner.History };
    }
    private static object MeasureReentry()
    {
        var owner = Create(true);
        var root = new Leaf("nested-template", new(23, 25), owner.History);
        owner.InitialHeader.MeasureEntry = () => owner.Template = new() { Factory = _ => { owner.Factories++; owner.History.Add("nested-template-factory"); return root; } };
        owner.Measure(Available); var measured = Snapshot(owner);
        owner.Arrange(Final); var arranged = Snapshot(owner);
        Layout(owner);
        return new { measured, arranged, later = Snapshot(owner), root = LeafSnapshot(root), owner.History };
    }
    private static object Legacy()
    {
        var owner = new LegacyProbe(); Layout(owner); Layout(owner);
        return new { owner.CoreMeasures, owner.CoreArranges, snapshot = Snapshot(owner), owner.History };
    }
    private static Probe Create(bool forward) => new() { Forward = forward };
    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static object Snapshot(Probe owner) => new
    {
        owner.Measures, owner.Arranges, owner.Factories, owner.DesiredSize, owner.RenderSize, owner.Bounds, owner.IsMeasureValid, owner.IsArrangeValid,
        header = Label(owner.Header), content = Label(owner.Content), templatePresent = owner.Template is not null,
        hosts = owner.VisualChildren.Select(child => new { type = child.GetType().Name, sameHeader = ReferenceEquals(child, owner.HeaderHost), sameContent = ReferenceEquals(child, owner.ContentHost) }).ToArray(),
        headerHost = HostSnapshot(owner.HeaderHost), contentHost = HostSnapshot(owner.ContentHost),
        oldHeader = LeafSnapshot(owner.InitialHeader), oldContent = LeafSnapshot(owner.InitialContent),
    };
    private static object HostSnapshot(ContentControl host) => new
    {
        content = Label(host.Content), hasTemplate = host.ContentTemplate is not null, attached = host.VisualParent is not null,
        host.DesiredSize, host.RenderSize, host.Bounds, children = host.VisualChildren.Select(child => child is Leaf leaf ? (object)LeafSnapshot(leaf) : child.GetType().Name).ToArray(),
    };
    private static object LeafSnapshot(Leaf leaf) => new { leaf.Label, leaf.Measures, leaf.Arranges, leaf.DesiredSize, leaf.RenderSize, leaf.Bounds, visualParent = leaf.VisualParent?.GetType().Name, logicalParent = leaf.Parent?.GetType().Name };
    private static string? Label(object? value) => value switch { Leaf leaf => leaf.Label, string text => text, null => null, _ => value.GetType().Name };
    private static Row Case(string name, Func<object> run)
    {
        try { return new(name, run(), null); }
        catch (Exception error) { return new(name, null, new { type = error.GetType().FullName, error.Message, error.StackTrace }); }
    }
    private sealed record Row(string Name, object? Observation, object? Unexpected);
    private class Probe : HeaderedContentControl
    {
        public Probe()
        {
            HeaderHost = (ContentControl)VisualChildren[0]; ContentHost = (ContentControl)VisualChildren[1];
            InitialHeader = new("initial-header", new(12, 12), History); InitialContent = new("initial-content", new(30, 20), History);
            Header = InitialHeader; Content = InitialContent;
        }
        public List<string> History { get; } = [];
        public Leaf InitialHeader { get; }
        public Leaf InitialContent { get; }
        public ContentControl HeaderHost { get; }
        public ContentControl ContentHost { get; }
        public bool Forward { get; set; } = true;
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int Factories { get; set; }
        public Action? MeasureEntry { get; set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; History.Add("owner-measure"); var entry = MeasureEntry; MeasureEntry = null; entry?.Invoke(); return Forward ? base.MeasureOverride(constraint: constraint) : new(17, 19); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; History.Add("owner-arrange"); return Forward ? base.ArrangeOverride(arrangeBounds: arrangeBounds) : new(17, 19); }
    }
    private sealed class LegacyProbe : Probe
    {
        public int CoreMeasures { get; private set; }
        public int CoreArranges { get; private set; }
        protected override Size MeasureCore(Size availableSize) { CoreMeasures++; History.Add("legacy-measure"); return base.MeasureCore(availableSize); }
        protected override void ArrangeCore(Size finalSize) { CoreArranges++; History.Add("legacy-arrange"); base.ArrangeCore(finalSize); }
    }
    private sealed class Leaf(string label, Size extent, List<string> history) : FrameworkElement
    {
        public string Label { get; } = label;
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public Action? MeasureEntry { get; set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; history.Add("leaf-measure:" + Label); var entry = MeasureEntry; MeasureEntry = null; entry?.Invoke(); return extent; }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; history.Add("leaf-arrange:" + Label); return finalSize; }
    }
    private sealed class Selector(Func<object?, DependencyObject, DataTemplate?> callback) : DataTemplateSelector
    {
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container) => callback(item, container);
    }
    private sealed class FormattingHeader(Action callback)
    {
        private Action? _callback = callback;
        public override string ToString() { var action = _callback; _callback = null; action?.Invoke(); return "outer-format"; }
    }
}
