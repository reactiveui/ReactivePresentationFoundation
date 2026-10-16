using System.Collections.Specialized;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

// RPF-only finite BEFORE journal. Template.Factory/VisualChildren are extensions;
// native WPF theme trees and callback ordering have not been observed.
public static class ItemsBeforeCalls
{
    private static readonly Size Available = new(100, 80);
    private static readonly Rect Final = new(2, 3, 100, 80);

    public static int Run()
    {
        var observations = new[]
        {
            Case("own-item", Direct), Case("generated-item", Generated),
            Case("template-present", () => Template(false)), Case("template-applied-explicitly", () => Template(true)),
            Case("prepare-failure", PrepareFailure), Case("reset-first-clear-failure", ClearFailure),
            Case("prepare-add-reentry", PrepareReentry), Case("headered-partial-route", Headered),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "RPF-only observed lifecycle; no native-order assertion", ownerThread = Environment.CurrentManagedThreadId, observations }));
        return observations.All(item => item.Unexpected is null) ? 31 : 0;
    }

    private static Result Case(string name, Func<object> run)
    {
        try { return new(name, run(), null); }
        catch (Exception error) { return new(name, null, new { type = error.GetType().FullName, error.Message, error.StackTrace }); }
    }

    private static object Direct()
    {
        var owner = new Probe();
        var leaf = new Leaf("own", owner.History);
        owner.Items.Add(leaf);
        var before = Snapshot(owner);
        owner.Measure(Available);
        var measured = Snapshot(owner);
        owner.Arrange(Final);
        var arranged = Snapshot(owner);
        Layout(owner);
        return new { before, measured, arranged, cached = Snapshot(owner), history = owner.History };
    }

    private static object Generated()
    {
        var owner = CreateGenerated();
        owner.Items.Add(new Data("generated"));
        Layout(owner);
        var first = Snapshot(owner);
        Layout(owner);
        return new { first, cached = Snapshot(owner), history = owner.History };
    }

    private static object Template(bool apply)
    {
        var owner = new Probe();
        owner.Items.Add(new Leaf("item", owner.History));
        var root = new Leaf("template", owner.History);
        owner.Template = new() { Factory = _ => { owner.TemplateFactories++; owner.History.Add("template-factory"); return root; } };
        var applied = apply && owner.ApplyTemplate();
        Layout(owner);
        return new { applied, snapshot = Snapshot(owner), templateMeasures = root.Measures, templateArranges = root.Arranges,
            templateOwned = ReferenceEquals(root.VisualParent, owner), history = owner.History };
    }

    private static object PrepareFailure()
    {
        var owner = CreateGenerated();
        owner.Items.Add(new Data("old"));
        Layout(owner);
        var retained = owner.VisualChildren[0].VisualChildren[0];
        owner.Items.Add(new Data("bad"));
        owner.FailPreparation = true;
        Exception? caught = null;
        try { owner.Measure(Available); } catch (Exception error) { caught = error; }
        var failed = Snapshot(owner);
        var priorRetained = ReferenceEquals(owner.VisualChildren[0].VisualChildren[0], retained);
        owner.FailPreparation = false;
        Layout(owner);
        return new { sameException = ReferenceEquals(caught, owner.FirstFailure), priorRetained, failed, recovered = Snapshot(owner), history = owner.History };
    }

    private static object ClearFailure()
    {
        var owner = CreateGenerated();
        owner.Items.Add(new Data("first")); owner.Items.Add(new Data("second"));
        Layout(owner);
        var containers = owner.VisualChildren[0].VisualChildren.Cast<FrameworkElement>().ToArray();
        owner.FailClear = true;
        Exception? caught = null;
        try { owner.Items.Clear(); } catch (Exception error) { caught = error; }
        return new { sameFirstException = ReferenceEquals(caught, owner.FirstFailure), snapshot = Snapshot(owner),
            detached = containers.Select(item => item.VisualParent is null).ToArray(),
            contexts = containers.Select(item => item.DataContext?.ToString()).ToArray(), history = owner.History };
    }

    private static object PrepareReentry()
    {
        var owner = CreateGenerated();
        owner.Items.Add(new Data("first"));
        owner.PrepareAction = () => owner.Items.Add(new Data("nested"));
        owner.Measure(Available);
        var first = Snapshot(owner);
        owner.Arrange(Final);
        var recovered = Snapshot(owner);
        Layout(owner);
        return new { first, recovered, cached = Snapshot(owner), history = owner.History };
    }

    private static object Headered()
    {
        var history = new List<string>();
        var owner = new HeaderProbe { Header = new Leaf("header", history) };
        owner.Items.Add(new Leaf("item", history));
        Layout(owner);
        return new { owner.Measures, owner.Arranges, owner.DesiredSize, owner.RenderSize, owner.IsMeasureValid, owner.IsArrangeValid, history };
    }

    private static Probe CreateGenerated()
    {
        var owner = new Probe();
        owner.ItemTemplate = new() { Factory = item => { owner.History.Add("item-template:" + Label(item)); return new Leaf(Label(item), owner.History); } };
        return owner;
    }

    private static void Layout(UIElement owner) { owner.Measure(Available); owner.Arrange(Final); }
    private static string Label(object? value) => value switch { Data data => data.Name, Leaf leaf => leaf.LabelName, null => "null", _ => value.GetType().Name };
    private static object Snapshot(Probe owner) => new
    {
        owner.Measures, owner.Arranges, owner.FactoryCalls, owner.PrepareCalls, owner.ClearCalls, owner.Changes, owner.TemplateFactories,
        itemCount = owner.Items.Count, owner.DesiredSize, owner.RenderSize, owner.IsMeasureValid, owner.IsArrangeValid,
        visualCount = owner.VisualChildren.Count, hostChildren = owner.VisualChildren[0].VisualChildren.Count,
        containers = owner.VisualChildren[0].VisualChildren.OfType<FrameworkElement>().Select(item => new
        {
            type = item.GetType().Name, data = Label(item.DataContext), item.DesiredSize, item.RenderSize,
            attachedToHost = ReferenceEquals(item.VisualParent, owner.VisualChildren[0]),
        }).ToArray(),
    };

    private sealed record Data(string Name);
    private sealed record Result(string Name, object? Observation, object? Unexpected);
    private sealed class Probe : ItemsControl
    {
        public List<string> History { get; } = [];
        public InvalidOperationException FirstFailure { get; } = new("first lifecycle failure");
        public InvalidOperationException LaterFailure { get; } = new("later lifecycle failure");
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        public int FactoryCalls { get; private set; }
        public int PrepareCalls { get; private set; }
        public int ClearCalls { get; private set; }
        public int Changes { get; private set; }
        public int TemplateFactories { get; set; }
        public bool FailPreparation { get; set; }
        public bool FailClear { get; set; }
        public Action? PrepareAction { get; set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; History.Add("owner-measure"); return base.MeasureOverride(constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; History.Add("owner-arrange"); return base.ArrangeOverride(arrangeBounds); }
        protected override DependencyObject GetContainerForItemOverride() { FactoryCalls++; History.Add("container-factory"); return base.GetContainerForItemOverride(); }
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            PrepareCalls++; History.Add("prepare:" + Label(item)); base.PrepareContainerForItemOverride(element, item);
            var action = PrepareAction; PrepareAction = null; action?.Invoke();
            if (FailPreparation && item is Data { Name: "bad" }) throw FirstFailure;
        }
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            ClearCalls++; History.Add("clear:" + Label(item)); base.ClearContainerForItemOverride(element, item);
            if (FailClear) throw ClearCalls == 1 ? FirstFailure : LaterFailure;
        }
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e) { base.OnItemsChanged(e); Changes++; History.Add("items-changed:" + e.Action); }
    }
    private sealed class HeaderProbe : HeaderedItemsControl
    {
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size constraint) { Measures++; return base.MeasureOverride(constraint); }
        protected override Size ArrangeOverride(Size arrangeBounds) { Arranges++; return base.ArrangeOverride(arrangeBounds); }
    }
    private sealed class Leaf(string name, List<string> history) : FrameworkElement
    {
        public string LabelName { get; } = name;
        public int Measures { get; private set; }
        public int Arranges { get; private set; }
        protected override Size MeasureOverride(Size availableSize) { Measures++; history.Add("leaf-measure:" + LabelName); return new(17, 19); }
        protected override Size ArrangeOverride(Size finalSize) { Arranges++; history.Add("leaf-arrange:" + LabelName); return finalSize; }
    }
}
