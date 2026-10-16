using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

public static class GroupDescriptionFollowupObserver
{
    public static int CurrentVsOldAlias()
    {
        var probe = new Probe();
        var aliases = new List<SortDescriptionCollection>();
        var firstComparer = new StableComparer();
        var secondComparer = new StableComparer();
        var rows = new List<object>();
        string? Custom() => ReferenceEquals(probe.CustomSort, firstComparer) ? "first" : ReferenceEquals(probe.CustomSort, secondComparer) ? "second" : probe.CustomSort is null ? null : "other";
        object State() => new { custom = Custom(), serializeSorts = probe.ShouldSerializeSortDescriptions(), serializeNames = probe.ShouldSerializeGroupNames(), aliases = aliases.Select((collection, index) => new { index, items = Items(collection) }).ToArray() };
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) => probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, state = State() });
        void Step(string name, Action action) { probe.Trace.Add(new { tag = "step", name }); var outcome = Capture(action); rows.Add(new { name, outcome, state = State() }); }
        Step("cold-custom-first", () => probe.CustomSort = firstComparer);
        Step("explicit-read-alias0", () => aliases.Add(probe.SortDescriptions));
        var first = aliases[0];
        ((System.Collections.Specialized.INotifyCollectionChanged)first).CollectionChanged += (_, e) => probe.Trace.Add(new { tag = "alias0", action = e.Action.ToString(), state = State() });
        Step("active0-add-A", () => first.Add(new("A", ListSortDirection.Ascending)));
        Step("custom-second-resets-current", () => probe.CustomSort = secondComparer);
        Step("explicit-read-alias1", () => aliases.Add(probe.SortDescriptions));
        var second = aliases[1];
        ((System.Collections.Specialized.INotifyCollectionChanged)second).CollectionChanged += (_, e) => probe.Trace.Add(new { tag = "alias1", action = e.Action.ToString(), state = State() });
        Step("old0-add-detached-B", () => first.Add(new("OldB", ListSortDirection.Descending)));
        Step("active1-add-C", () => second.Add(new("CurrentC", ListSortDirection.Ascending)));
        Step("active1-replace-D", () => second[0] = new("CurrentD", ListSortDirection.Descending));
        Step("custom-null-resets-current", () => probe.CustomSort = null);
        Step("explicit-read-alias2", () => aliases.Add(probe.SortDescriptions));
        Step("old1-clear", second.Clear);
        Step("active2-add-E", () => aliases[2].Add(new("CurrentE", ListSortDirection.Ascending)));
        Step("active2-clear", aliases[2].Clear);
        Step("names-add", () => probe.GroupNames.Add("Named"));
        Step("names-clear", probe.GroupNames.Clear);
        return Print(new { rows, same01 = ReferenceEquals(aliases[0], aliases[1]), same12 = ReferenceEquals(aliases[1], aliases[2]), probe.Trace });
    }

    public static int OwnerCallbackBoundaries()
    {
        var scenarios = new List<object>();
        foreach (var targetName in new[] { "SortDescriptions", "CustomSort" })
        {
            var probe = new Probe();
            var old = probe.SortDescriptions;
            old.Add(new("Old", ListSortDirection.Ascending));
            var comparer = new StableComparer();
            var expected = new InvalidOperationException("owner-" + targetName);
            var triggered = false;
            PropertyChangedEventHandler handler = (_, e) =>
            {
                probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, customAccepted = ReferenceEquals(probe.CustomSort, comparer), serialize = probe.ShouldSerializeSortDescriptions(), old = Items(old) });
                if (e?.PropertyName == targetName) { triggered = true; throw expected; }
            };
            ((INotifyPropertyChanged)probe).PropertyChanged += handler;
            Exception? failure = null;
            try { probe.CustomSort = comparer; } catch (Exception error) { failure = error; }
            var beforeGetter = new { customAccepted = ReferenceEquals(probe.CustomSort, comparer), serialize = probe.ShouldSerializeSortDescriptions(), old = Items(old) };
            ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
            var current = probe.SortDescriptions;
            scenarios.Add(new { name = "throw-" + targetName, triggered, sameExpected = ReferenceEquals(failure, expected), error = failure?.GetType().FullName, beforeGetter, sameAlias = ReferenceEquals(old, current), current = Items(current), probe.Trace });
        }
        foreach (var targetName in new[] { "SortDescriptions", "CustomSort" })
        {
            var probe = new Probe();
            var old = probe.SortDescriptions;
            old.Add(new("Old", ListSortDirection.Ascending));
            var outer = new StableComparer();
            var inner = new StableComparer();
            var entered = false;
            string? Current() => ReferenceEquals(probe.CustomSort, outer) ? "outer" : ReferenceEquals(probe.CustomSort, inner) ? "inner" : probe.CustomSort is null ? null : "other";
            PropertyChangedEventHandler handler = (_, e) =>
            {
                probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, custom = Current(), serialize = probe.ShouldSerializeSortDescriptions() });
                if (entered || e?.PropertyName != targetName) return;
                entered = true;
                probe.CustomSort = inner;
                if (targetName == "CustomSort") probe.SortDescriptions.Add(new("Nested", ListSortDirection.Descending));
            };
            ((INotifyPropertyChanged)probe).PropertyChanged += handler;
            var outcome = Capture(() => probe.CustomSort = outer);
            var beforeGetter = new { custom = Current(), serialize = probe.ShouldSerializeSortDescriptions(), old = Items(old) };
            ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
            var current = probe.SortDescriptions;
            scenarios.Add(new { name = "reenter-" + targetName, entered, outcome, beforeGetter, sameAlias = ReferenceEquals(old, current), current = Items(current), finalCustom = Current(), probe.Trace });
        }
        return Print(new { scenarios });
    }

    private static object[] Items(SortDescriptionCollection collection) => collection.Select(value => (object)new { value.PropertyName, direction = value.Direction.ToString(), value.IsSealed }).ToArray();
    private static object Capture(Action action) { try { action(); return new { error = (string?)null }; } catch (Exception error) { return new { error = error.GetType().FullName }; } }
    private static int Print(object value) { Console.WriteLine(JsonSerializer.Serialize(value)); return 31; }
    private sealed class StableComparer : IComparer { public int Compare(object? x, object? y) => 0; }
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
        { add { Trace.Add(new { tag = "virtual-add" }); base.PropertyChanged += value; } remove { Trace.Add(new { tag = "virtual-remove" }); base.PropertyChanged -= value; } }
#nullable disable annotations
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
#nullable restore annotations
        { Trace.Add(new { tag = "virtual-on", name = e?.PropertyName }); base.OnPropertyChanged(e); }
    }
}
