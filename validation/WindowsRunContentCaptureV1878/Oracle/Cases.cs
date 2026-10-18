using System.Collections;
using System.Windows;
using System.Windows.Documents;

internal sealed class CaseRecord(string id)
{
    public string Id { get; } = id;
    public List<object> Timeline { get; } = [];
    public object? SetupError { get; set; }
}

internal static class Cases
{
    private static CaseRecord? current;
    private static int sequence;
    private static int callbackDepth;
    private static int observationDepth;
    private static readonly Dictionary<object, int> objectIds = new(ReferenceEqualityComparer.Instance);
    internal static IReadOnlyList<CaseRecord> Capture()
    {
        var result = new List<CaseRecord>();
        Case("metadata-fresh", () => { var run = new MetadataRun(); Snapshot("fresh", run); });
        Case("metadata-equal-setter", () => { var run = new MetadataRun(); Transition("Text=metadata", run, () => run.Text = "metadata"); });
        Case("metadata-changed-setter", () => { var run = new MetadataRun(); Transition("Text=changed", run, () => run.Text = "changed"); });
        Case("metadata-string-constructor-equal", () => { var run = new MetadataRun("metadata"); Snapshot("after-string-constructor", run); });
        Case("metadata-string-constructor-changed", () => { var run = new MetadataRun("constructor"); Snapshot("after-string-constructor", run); });
        Case("coercion-first-setter-unobserved", () => { var run = new AlwaysCoercedRun(); Unobserved("Text=input", run, () => run.Text = "input"); });
        Case("coercion-first-setter-observed", () => { var run = new AlwaysCoercedRun(); Transition("Text=input", run, () => run.Text = "input"); });
        Case("coercion-direct-unobserved", () => { var run = new AlwaysCoercedRun(); Unobserved("CoerceValue(TextProperty)", run, () => run.CoerceValue(Run.TextProperty)); });
        Case("coercion-direct-observed", () => { var run = new AlwaysCoercedRun(); Transition("CoerceValue(TextProperty)", run, () => run.CoerceValue(Run.TextProperty)); });
        Case("style-fresh-equal-metadata", () => { var run = new MetadataRun(); Transition("Style(text=metadata)", run, () => run.Style = TextStyle("metadata")); });
        Case("style-application-reassignment-replacement", () =>
        {
            var run = new MetadataRun();
            var first = TextStyle("styled");
            Transition("first-style-text=styled", run, () => run.Style = first);
            Transition("same-style-object", run, () => run.Style = first);
            Transition("new-style-equal-text=styled", run, () => run.Style = TextStyle("styled"));
            Transition("new-style-changed-text=replacement", run, () => run.Style = TextStyle("replacement"));
        });
        Case("equal-assignment-after-setter-content", () =>
        {
            var run = new MetadataRun();
            Unobserved("seed-Text=actual", run, () => run.Text = "actual");
            Transition("equal-Text=actual", run, () => run.Text = "actual");
        });
        Case("equal-assignment-after-constructor-content", () => { var run = new MetadataRun("metadata"); Transition("Text=metadata", run, () => run.Text = "metadata"); });
        Case("equal-assignment-after-public-range-edit", () =>
        {
            var run = new MetadataRun();
            Unobserved("ContentStart.InsertTextInRun(actual)", run, () => run.ContentStart.InsertTextInRun("actual"));
            Transition("Text=actual", run, () => run.Text = "actual");
        });
        Case("null-base-normalization", () => { var run = new Run("actual"); Transition("Text=null", run, () => run.Text = null!); });
        Case("null-inherited-coercion", () => { var run = new MetadataRun("actual"); Transition("Text=null", run, () => run.Text = null!); });
        Case("null-override-coercion-fresh", () => { var run = new NullPassthroughRun(); Transition("Text=null", run, () => run.Text = null!); });
        Case("null-override-coercion-after-content", () => { var run = new NullPassthroughRun("actual"); Transition("Text=null", run, () => run.Text = null!); });
        Case("derived-callback-reentry", () => { var run = new ReentrantRun(); Transition("Text=outer (derived callback sets inner)", run, () => run.Text = "outer"); });
        Case("parent-cursor-across-initially-empty-derived-run", () =>
        {
            var run = new MetadataRun();
            var parent = new Span();
            parent.Inlines.Add(new Run("head"));
            parent.Inlines.Add(run);
            parent.Inlines.Add(new Run("tail"));
            Snapshot("child-before-parent-test", run);
            Snapshot("parent-before", parent);
            var cursors = PrepareCursors(parent, "parent-old", 2);
            Operation("child.Text=changed", () => run.Text = "changed");
            ProbeCursors(cursors, "parent-old-after");
            Snapshot("child-after-parent-test", run);
            Snapshot("parent-after", parent);
        });
        return result;

        void Case(string id, Action body)
        {
            var row = new CaseRecord(id);
            result.Add(row);
            current = row;
            sequence = callbackDepth = observationDepth = 0;
            objectIds.Clear();
            try { body(); }
            catch (Exception error) { row.SetupError = Evidence.Error(error); }
            finally { current = null; }
        }
    }

    private static Style TextStyle(string value)
    {
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(Run.TextProperty, value));
        return style;
    }
    private static void Add(string kind, string label, object? value) => current?.Timeline.Add(new { sequence = ++sequence, kind, label, value });
    private static object Value(object? value) => value switch
    {
        null => new { kind = "null" },
        string text => new { kind = "string", value = text },
        bool flag => new { kind = "boolean", value = flag },
        DependencyObject d => new { kind = "dependency-object", type = d.GetType().FullName, identity = ObjectId(d) },
        _ => new { kind = "other", type = value.GetType().FullName }
    };
    private static int ObjectId(object value)
    {
        if (!objectIds.TryGetValue(value, out var id)) objectIds.Add(value, id = objectIds.Count + 1);
        return id;
    }
    private static object Read(Func<object?> read)
    {
        try { return new { ok = true, value = Value(read()), error = (object?)null }; }
        catch (Exception error) { return new { ok = false, value = (object?)null, error = Evidence.Error(error) }; }
    }
    private static void Operation(string label, Action action, bool rethrow = false)
    {
        Add("operation-begin", label, null);
        try { action(); Add("operation-end", label, new { ok = true }); }
        catch (Exception error)
        {
            Add("operation-end", label, new { ok = false, error = Evidence.Error(error) });
            if (rethrow) throw;
        }
    }
    private static void Unobserved(string label, Run run, Action action)
    {
        Add("protocol", "no-text-range-or-cursor-read-before-operation", null);
        Operation(label, action);
        Snapshot("after", run);
    }
    private static void Transition(string label, Run run, Action action)
    {
        Snapshot(label + ":before", run);
        var cursors = PrepareCursors(run, label + ":old", 1);
        Operation(label, action);
        // Probe old cursors before new Text/ContentStart/fresh enumeration reads.
        ProbeCursors(cursors, label + ":old-after");
        Snapshot(label + ":after", run);
    }
    private static void Snapshot(string label, TextElement element)
    {
        Add("snapshot-begin", label, Value(element));
        if (element is Run run) Add("readable-Text", label, Read(() => run.Text));
        Add("TextRange(ContentStart,ContentEnd).Text", label, Read(() => new TextRange(element.ContentStart, element.ContentEnd).Text));
        Add("fresh-logical-children", label, ReadChildren(element));
        Add("snapshot-end", label, null);
    }
    private static object ReadChildren(DependencyObject owner)
    {
        var items = new List<object>();
        try
        {
            var cursor = LogicalTreeHelper.GetChildren(owner).GetEnumerator();
            for (var i = 0; i < 64; i++)
            {
                if (!cursor.MoveNext()) return new { ok = true, items, error = (object?)null };
                items.Add(Value(cursor.Current));
            }
            throw new InvalidOperationException("Harness enumeration limit exceeded (64).");
        }
        catch (Exception error) { return new { ok = false, items, error = Evidence.Error(error) }; }
    }
    private static List<(string Name, IEnumerator Cursor)> PrepareCursors(DependencyObject owner, string label, int advances)
    {
        var result = new List<(string Name, IEnumerator Cursor)>();
        foreach (var state in new[] { "not-started", "positioned-unread", "positioned-cached", "exhausted" })
        {
            var cursor = LogicalTreeHelper.GetChildren(owner).GetEnumerator();
            result.Add((state, cursor));
            Add("cursor-created", label + ":" + state, new { advances });
            if (state == "not-started")
                Add("cursor-before-Current", label + ":" + state, Read(() => cursor.Current));
            else if (state == "exhausted")
            {
                for (var i = 0; ; i++)
                {
                    if (i == 64) throw new InvalidOperationException("Harness cursor preparation limit exceeded (64).");
                    var moved = cursor.MoveNext();
                    Add("cursor-before-MoveNext", label + ":" + state, new { ok = true, value = moved });
                    if (!moved) break;
                    Add("cursor-before-Current", label + ":" + state, Read(() => cursor.Current));
                }
                Add("cursor-before-Current", label + ":" + state, Read(() => cursor.Current));
            }
            else
            {
                for (var i = 0; i < advances; i++) Add("cursor-before-MoveNext", label + ":" + state, Read(() => cursor.MoveNext()));
                if (state == "positioned-cached") Add("cursor-before-Current", label + ":" + state, Read(() => cursor.Current));
                else Add("protocol", label + ":positioned-unread-Current-intentionally-unread", null);
            }
        }
        return result;
    }
    private static void ProbeCursors(List<(string Name, IEnumerator Cursor)> cursors, string label)
    {
        foreach (var (name, cursor) in cursors)
        {
            var id = label + ":" + name;
            Add("old-Current", id, Read(() => cursor.Current));
            Add("old-MoveNext", id, Read(() => cursor.MoveNext()));
            Add("old-Current-after-MoveNext", id, Read(() => cursor.Current));
            Add("old-Reset", id, Read(() => { cursor.Reset(); return "void"; }));
            Add("old-Current-after-Reset", id, Read(() => cursor.Current));
            Add("old-MoveNext-after-Reset", id, Read(() => cursor.MoveNext()));
            Add("old-Current-after-reset-MoveNext", id, Read(() => cursor.Current));
        }
    }

    internal static void Changed(string label, DependencyObject d, DependencyPropertyChangedEventArgs e, Action? reenter = null)
    {
        callbackDepth++;
        try
        {
            Add("derived-property-changed-enter", label, new { callbackDepth, owner = Value(d), oldValue = Value(e.OldValue), newValue = Value(e.NewValue) });
            CallbackReads(label + ":enter", (Run)d, readText: true);
            if (reenter != null) Operation("callback-reentry:" + label, reenter, rethrow: true);
            CallbackReads(label + ":exit", (Run)d, readText: true);
            Add("derived-property-changed-exit", label, new { callbackDepth });
        }
        finally { callbackDepth--; }
    }
    internal static object Coerce(string label, DependencyObject d, object value, object? result)
    {
        Add("derived-coerce-enter", label, new { input = Value(value) });
        CallbackReads(label, (Run)d, readText: false);
        Add("derived-coerce-return", label, new { result = Value(result) });
        return result!;
    }
    private static void CallbackReads(string label, Run run, bool readText)
    {
        if (observationDepth != 0) { Add("protocol", label + ":recursive-observation-suppressed", null); return; }
        observationDepth++;
        try
        {
            if (readText) Add("callback-readable-Text", label, Read(() => run.Text));
            else Add("protocol", label + ":Text-getter-omitted-inside-coerce", null);
            Add("callback-TextRange", label, Read(() => new TextRange(run.ContentStart, run.ContentEnd).Text));
        }
        finally { observationDepth--; }
    }
}

internal class MetadataRun : Run
{
    static MetadataRun() => TextProperty.OverrideMetadata(typeof(MetadataRun), new FrameworkPropertyMetadata("metadata", OnChanged));
    internal static void EnsureMetadata() { }
    internal MetadataRun() { }
    internal MetadataRun(string value) : base(value) { }
    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => Cases.Changed("MetadataRun", d, e);
}
internal sealed class AlwaysCoercedRun : MetadataRun
{
    static AlwaysCoercedRun()
    {
        MetadataRun.EnsureMetadata();
        TextProperty.OverrideMetadata(typeof(AlwaysCoercedRun), new FrameworkPropertyMetadata("metadata", OnChanged, Coerce));
    }
    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => Cases.Changed("AlwaysCoercedRun", d, e);
    private static object Coerce(DependencyObject d, object value) => Cases.Coerce("AlwaysCoercedRun", d, value, "coerced");
}
internal sealed class NullPassthroughRun : MetadataRun
{
    static NullPassthroughRun()
    {
        MetadataRun.EnsureMetadata();
        TextProperty.OverrideMetadata(typeof(NullPassthroughRun), new FrameworkPropertyMetadata("metadata", OnChanged, Coerce));
    }
    internal NullPassthroughRun() { }
    internal NullPassthroughRun(string value) : base(value) { }
    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => Cases.Changed("NullPassthroughRun", d, e);
    private static object Coerce(DependencyObject d, object value) => Cases.Coerce("NullPassthroughRun", d, value, value);
}
internal sealed class ReentrantRun : MetadataRun
{
    private bool entered;
    static ReentrantRun()
    {
        MetadataRun.EnsureMetadata();
        TextProperty.OverrideMetadata(typeof(ReentrantRun), new FrameworkPropertyMetadata("metadata", OnChanged));
    }
    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var run = (ReentrantRun)d;
        Action? reenter = null;
        if (!run.entered && Equals(e.NewValue, "outer"))
        {
            run.entered = true;
            reenter = () => run.Text = "inner";
        }
        Cases.Changed("ReentrantRun", d, e, reenter);
    }
}
