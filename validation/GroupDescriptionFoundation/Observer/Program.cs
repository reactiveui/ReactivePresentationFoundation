using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

public static class GroupDescriptionPolicyObserver
{
    public static int InitialAndNames()
    {
        var probe = new Probe();
        var trace = probe.Trace;
        var beforeReads = new { groups = probe.ShouldSerializeGroupNames(), sorts = probe.ShouldSerializeSortDescriptions() };
        var names = probe.GroupNames;
        var sorts = probe.SortDescriptions;
        var identity = new { namesStable = ReferenceEquals(names, probe.GroupNames), sortsStable = ReferenceEquals(sorts, probe.SortDescriptions) };
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) => trace.Add(new { tag = "owner", name = e?.PropertyName, count = names.Count });
        names.CollectionChanged += (_, e) => trace.Add(new { tag = "names", action = e.Action.ToString(), count = names.Count });
        var operations = new List<object>();
        operations.Add(Capture("add", () => names.Add("A")));
        operations.Add(Capture("replace", () => names[0] = "B"));
        operations.Add(Capture("remove", () => names.RemoveAt(0)));
        operations.Add(Capture("empty-clear", names.Clear));
        return Print(new { beforeReads, identity, operations, trace, after = new { names = names.Count, sorts = sorts.Count, custom = probe.CustomSort is null, serializeNames = probe.ShouldSerializeGroupNames(), serializeSorts = probe.ShouldSerializeSortDescriptions() } });
    }

    public static int ComparerAndSortTransitions()
    {
        var probe = new Probe();
        var trace = probe.Trace;
        var sorts = probe.SortDescriptions;
        var first = new TraceComparer("first", trace);
        var second = new TraceComparer("second", trace);
        string? Current() => ReferenceEquals(probe.CustomSort, first) ? "first" : ReferenceEquals(probe.CustomSort, second) ? "second" : probe.CustomSort is null ? null : "other";
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) => trace.Add(new { tag = "owner", name = e?.PropertyName, custom = Current(), count = sorts.Count });
        ((INotifyCollectionChanged)sorts).CollectionChanged += (_, e) => trace.Add(new { tag = "sorts", action = e.Action.ToString(), custom = Current(), count = sorts.Count });
        var operations = new List<object>();
        void Step(string name, Action action) { trace.Add(new { tag = "step", name }); operations.Add(Capture(name, action)); trace.Add(new { tag = "accepted", name, custom = Current(), count = sorts.Count, serialize = probe.ShouldSerializeSortDescriptions() }); }
        Step("set-first-empty", () => probe.CustomSort = first);
        Step("repeat-first", () => probe.CustomSort = first);
        Step("set-second", () => probe.CustomSort = second);
        Step("clear-custom", () => probe.CustomSort = null);
        Step("repeat-null", () => probe.CustomSort = null);
        Step("add-sort", () => sorts.Add(new("A", ListSortDirection.Ascending)));
        Step("set-first-with-sort", () => probe.CustomSort = first);
        Step("add-sort-with-custom", () => sorts.Add(new("B", ListSortDirection.Descending)));
        Step("replace-sort", () => sorts[0] = new("C", ListSortDirection.Ascending));
        Step("clear-sorts", sorts.Clear);
        Step("empty-clear-sorts", sorts.Clear);
        return Print(new { operations, trace });
    }

    public static int EqualityDirection()
    {
        var probe = new Probe();
        var trace = probe.Trace;
        var leftTrue = new EqualityName("leftTrue", true, trace);
        var rightFalse = new EqualityName("rightFalse", false, trace);
        var leftFalse = new EqualityName("leftFalse", false, trace);
        var rightTrue = new EqualityName("rightTrue", true, trace);
        var expected = new InvalidOperationException("equality-sentinel");
        var throwing = new EqualityName("throwing", false, trace, expected);
        var rows = new List<object>();
        void Check(string name, object? left, object? right)
        {
            try { rows.Add(new { name, result = probe.NamesMatch(left, right), error = (string?)null }); }
            catch (Exception error) { rows.Add(new { name, error = error.GetType().FullName, sameExpected = ReferenceEquals(error, expected) }); }
        }
        Check("null-null", null, null);
        Check("null-left", null, leftTrue);
        Check("left-null", leftTrue, null);
        Check("leftTrue-rightFalse", leftTrue, rightFalse);
        Check("leftFalse-rightTrue", leftFalse, rightTrue);
        Check("same-reference", leftTrue, leftTrue);
        Check("throw-left", throwing, rightTrue);
        Check("throw-right", leftFalse, throwing);
        return Print(new { rows, trace });
    }

    public static int VirtualRoutesAndNullArgs()
    {
        var probe = new Probe();
        var trace = probe.Trace;
        var calls = 0;
        PropertyChangedEventHandler handler = (sender, e) => { calls++; trace.Add(new { tag = "received", sameSender = ReferenceEquals(sender, probe), name = e?.PropertyName, nullArgs = e is null }); };
        var route = (INotifyPropertyChanged)probe;
        route.PropertyChanged += handler;
        var first = Capture("normal", () => probe.Raise(new("Explicit")));
        var second = Capture("null", () => probe.Raise(null));
        route.PropertyChanged -= handler;
        var removed = Capture("after-remove", () => probe.Raise(new("Removed")));
        probe.AddProtected(handler);
        var direct = Capture("protected", () => probe.Raise(new("Protected")));
        probe.RemoveProtected(handler);
        return Print(new { first, second, removed, direct, calls, trace });
    }

    public static int ColdCustomSort()
    {
        var probe = new Probe();
        var trace = probe.Trace;
        var comparer = new TraceComparer("cold", trace);
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) => trace.Add(new { tag = "owner", name = e?.PropertyName, sameCustom = ReferenceEquals(probe.CustomSort, comparer) });
        var operation = Capture("set-without-collection-getters", () => probe.CustomSort = comparer);
        var beforeReads = trace.ToArray();
        var groups = probe.GroupNames;
        var sorts = probe.SortDescriptions;
        return Print(new { operation, beforeReads, afterReads = new { groups = groups.Count, sorts = sorts.Count, sameCustom = ReferenceEquals(probe.CustomSort, comparer) }, trace });
    }

    public static int ThrowingSortClear()
    {
        var probe = new Probe();
        var sorts = probe.SortDescriptions;
        sorts.Add(new("A", ListSortDirection.Ascending));
        var comparer = new TraceComparer("outer", probe.Trace);
        var expected = new InvalidOperationException("sort-event-sentinel");
        ((INotifyCollectionChanged)sorts).CollectionChanged += (_, e) => { probe.Trace.Add(new { tag = "throw-sort", action = e.Action.ToString(), count = sorts.Count, customAccepted = ReferenceEquals(probe.CustomSort, comparer) }); throw expected; };
        Exception? failure = null;
        try { probe.CustomSort = comparer; } catch (Exception error) { failure = error; }
        return Print(new { sameExpected = ReferenceEquals(failure, expected), error = failure?.GetType().FullName, finalCount = sorts.Count, finalCustomAccepted = ReferenceEquals(probe.CustomSort, comparer), probe.Trace });
    }

    public static int ThrowingOwnerNotification()
    {
        var probe = new Probe();
        var sorts = probe.SortDescriptions;
        var comparer = new TraceComparer("accepted", probe.Trace);
        probe.CustomSort = comparer;
        var expected = new InvalidOperationException("owner-event-sentinel");
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) => { probe.Trace.Add(new { tag = "throw-owner", name = e?.PropertyName, count = sorts.Count, customNull = probe.CustomSort is null }); throw expected; };
        Exception? failure = null;
        try { sorts.Add(new("B", ListSortDirection.Ascending)); } catch (Exception error) { failure = error; }
        return Print(new { sameExpected = ReferenceEquals(failure, expected), error = failure?.GetType().FullName, finalCount = sorts.Count, finalCustomNull = probe.CustomSort is null, probe.Trace });
    }

    public static int ReentrantComparer()
    {
        var probe = new Probe();
        var sorts = probe.SortDescriptions;
        sorts.Add(new("A", ListSortDirection.Ascending));
        var outer = new TraceComparer("outer", probe.Trace);
        var inner = new TraceComparer("inner", probe.Trace);
        var entered = false;
        ((INotifyCollectionChanged)sorts).CollectionChanged += (_, e) =>
        {
            probe.Trace.Add(new { tag = "sort-event", action = e.Action.ToString(), count = sorts.Count, outer = ReferenceEquals(probe.CustomSort, outer), inner = ReferenceEquals(probe.CustomSort, inner) });
            if (entered) return;
            entered = true;
            probe.CustomSort = inner;
        };
        var operation = Capture("outer-set", () => probe.CustomSort = outer);
        return Print(new { operation, entered, finalCount = sorts.Count, finalOuter = ReferenceEquals(probe.CustomSort, outer), finalInner = ReferenceEquals(probe.CustomSort, inner), probe.Trace });
    }

    private static object Capture(string name, Action action)
    {
        try { action(); return new { name, error = (string?)null, paramName = (string?)null }; }
        catch (Exception error) { return new { name, error = error.GetType().FullName, paramName = (error as ArgumentException)?.ParamName }; }
    }

    private static int Print(object observation) { Console.WriteLine(JsonSerializer.Serialize(observation)); return 31; }

    private sealed class Probe : GroupDescription
    {
        public List<object> Trace { get; } = [];
#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
#nullable restore annotations
            => item;
#nullable disable annotations
        protected override event PropertyChangedEventHandler PropertyChanged
#nullable restore annotations
        {
            add { Trace.Add(new { tag = "virtual-add" }); base.PropertyChanged += value; }
            remove { Trace.Add(new { tag = "virtual-remove" }); base.PropertyChanged -= value; }
        }
#nullable disable annotations
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
#nullable restore annotations
        { Trace.Add(new { tag = "virtual-on", name = e?.PropertyName, nullArgs = e is null }); base.OnPropertyChanged(e); }
        public void Raise(PropertyChangedEventArgs? args) => OnPropertyChanged(args);
        public void AddProtected(PropertyChangedEventHandler handler) => PropertyChanged += handler;
        public void RemoveProtected(PropertyChangedEventHandler handler) => PropertyChanged -= handler;
    }

    private sealed class TraceComparer(string name, List<object> trace) : IComparer
    {
        public int Compare(object? x, object? y) { trace.Add(new { tag = "compare", name }); return 0; }
        public override bool Equals(object? other) { trace.Add(new { tag = "comparer-equals", name }); return ReferenceEquals(this, other); }
        public override int GetHashCode() => 0;
    }

    private sealed class EqualityName(string name, bool result, List<object> trace, Exception? failure = null)
    {
        public override bool Equals(object? other)
        { trace.Add(new { tag = "equals", name, otherNull = other is null, same = ReferenceEquals(this, other) }); if (failure is not null) throw failure; return result; }
        public override int GetHashCode() => 0;
    }
}
