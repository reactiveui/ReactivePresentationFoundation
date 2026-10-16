using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text.Json;

public static class SortDescriptionCollectionPolicyObserver
{
    public static int ReplaceDifferent() => Replacement(false);
    public static int ReplaceEqual() => Replacement(true);

    private static int Replacement(bool equal)
    {
        var collection = Start();
        var trace = new List<object>();
        var retained = new List<NotifyCollectionChangedEventArgs>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) => { retained.Add(e); trace.Add(Event("observer", collection, e, sender)); };
        var item = equal ? new SortDescription("A", ListSortDirection.Ascending) : new SortDescription("NewC", ListSortDirection.Descending);
        var before = Items(collection);
        var outcome = Capture(() => collection[0] = item);
        return Print(new { equal, before, outcome, callerItem = Value(item), after = Items(collection), trace, retainedPayloads = retained.Select(Payload).ToArray() });
    }

    public static int InvalidIndexedWrites()
    {
        var collection = Start();
        var trace = new List<object>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) => trace.Add(Event("observer", collection, e, sender));
        var item = new SortDescription("InvalidInput", ListSortDirection.Ascending);
        var negative = Capture(() => collection[-1] = item);
        var pastEnd = Capture(() => collection[collection.Count] = item);
        var wrongType = Capture(() => ((IList)collection)[0] = new object());
        return Print(new { negative, pastEnd, wrongType, callerItem = Value(item), after = Items(collection), trace });
    }

    public static int ThrowOnRemove()
    {
        var collection = Start();
        var trace = new List<object>();
        var retained = new List<NotifyCollectionChangedEventArgs>();
        var expected = new InvalidOperationException("first-remove-sentinel");
        var triggered = false;
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) =>
        {
            retained.Add(e);
            trace.Add(Event("first", collection, e, sender));
            if (e.Action == NotifyCollectionChangedAction.Remove) { triggered = true; throw expected; }
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) => trace.Add(Event("second", collection, e, sender));
        Exception? failure = null;
        try { collection[0] = new("NewC", ListSortDirection.Descending); } catch (Exception error) { failure = error; }
        return Print(new { triggered, sameExpected = ReferenceEquals(failure, expected), error = failure?.GetType().FullName, after = Items(collection), trace, retainedPayloads = retained.Select(Payload).ToArray() });
    }

    public static int ReentryOnRemove()
    {
        var collection = Start();
        var trace = new List<object>();
        var retained = new List<NotifyCollectionChangedEventArgs>();
        var entered = false;
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) =>
        {
            retained.Add(e);
            trace.Add(Event("first", collection, e, sender));
            if (entered || e.Action != NotifyCollectionChangedAction.Remove) return;
            entered = true;
            trace.Add(new { tag = "nested-write-start", accepted = Items(collection) });
            collection[0] = new("Nested", ListSortDirection.Ascending);
            trace.Add(new { tag = "nested-write-return", accepted = Items(collection) });
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) => trace.Add(Event("second", collection, e, sender));
        var outcome = Capture(() => collection[0] = new("Outer", ListSortDirection.Descending));
        return Print(new { entered, outcome, after = Items(collection), trace, retainedPayloads = retained.Select(Payload).ToArray() });
    }

    public static int SubscriptionsOnRemove()
    {
        var collection = Start();
        var trace = new List<object>();
        var changed = false;
        NotifyCollectionChangedEventHandler second = (sender, e) => trace.Add(Event("second", collection, e, sender));
        NotifyCollectionChangedEventHandler added = (sender, e) => trace.Add(Event("added", collection, e, sender));
        NotifyCollectionChangedEventHandler? first = null;
        first = (sender, e) =>
        {
            trace.Add(Event("first", collection, e, sender));
            if (changed || e.Action != NotifyCollectionChangedAction.Remove) return;
            changed = true;
            ((INotifyCollectionChanged)collection).CollectionChanged -= first;
            ((INotifyCollectionChanged)collection).CollectionChanged -= second;
            ((INotifyCollectionChanged)collection).CollectionChanged += added;
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += first;
        ((INotifyCollectionChanged)collection).CollectionChanged += second;
        var outcome = Capture(() => collection[0] = new("NewC", ListSortDirection.Descending));
        return Print(new { changed, outcome, after = Items(collection), trace });
    }

    public static int AddRemoveClear()
    {
        var collection = new SortDescriptionCollection();
        var trace = new List<object>();
        var rows = new List<object>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) => trace.Add(Event("observer", collection, e, sender));
        void Step(string name, Action action) { trace.Add(new { tag = "step", name }); var outcome = Capture(action); rows.Add(new { name, outcome, accepted = Items(collection) }); }
        Step("add-A", () => collection.Add(new("A", ListSortDirection.Ascending)));
        Step("insert-B", () => collection.Insert(0, new("B", ListSortDirection.Descending)));
        Step("remove-A-by-value", () => collection.Remove(new("A", ListSortDirection.Ascending)));
        Step("remove-absent", () => collection.Remove(new("Absent", ListSortDirection.Ascending)));
        Step("remove-B-at-index", () => collection.RemoveAt(0));
        Step("empty-clear", collection.Clear);
        Step("add-before-clear", () => collection.Add(new("C", ListSortDirection.Ascending)));
        Step("nonempty-clear", collection.Clear);
        return Print(new { rows, trace, after = Items(collection) });
    }

    public static int EmptyCapabilities()
    {
        var collection = SortDescriptionCollection.Empty;
        var generic = (IList<SortDescription>)collection;
        var nongeneric = (IList)collection;
        var trace = new List<object>();
        NotifyCollectionChangedEventHandler handler = (sender, e) => trace.Add(Event("empty", collection, e, sender));
        ((INotifyCollectionChanged)collection).CollectionChanged += handler;
        var item = new SortDescription("A", ListSortDirection.Ascending);
        var rows = new[]
        {
            new { name = "typed-add", outcome = Capture(() => collection.Add(item)) },
            new { name = "typed-insert0", outcome = Capture(() => collection.Insert(0, item)) },
            new { name = "typed-set0", outcome = Capture(() => collection[0] = item) },
            new { name = "typed-removeAt0", outcome = Capture(() => collection.RemoveAt(0)) },
            new { name = "typed-remove-absent", outcome = Capture(() => collection.Remove(item)) },
            new { name = "typed-clear", outcome = Capture(collection.Clear) },
            new { name = "generic-add", outcome = Capture(() => generic.Add(item)) },
            new { name = "nongeneric-add", outcome = Capture(() => nongeneric.Add(item)) },
            new { name = "nongeneric-wrong-type", outcome = Capture(() => nongeneric.Add(new object())) },
        };
        ((INotifyCollectionChanged)collection).CollectionChanged -= handler;
        return Print(new { genericReadOnly = generic.IsReadOnly, nongenericReadOnly = nongeneric.IsReadOnly, nongenericFixedSize = nongeneric.IsFixedSize, count = collection.Count, rows, trace });
    }

    private static SortDescriptionCollection Start() => new() { new("A", ListSortDirection.Ascending), new("B", ListSortDirection.Descending) };
    private static object Event(string subscriber, SortDescriptionCollection collection, NotifyCollectionChangedEventArgs e, object? sender) => new { subscriber, sameSender = ReferenceEquals(sender, collection), payload = Payload(e), accepted = Items(collection) };
    private static object Payload(NotifyCollectionChangedEventArgs e) => new { action = e.Action.ToString(), e.NewStartingIndex, e.OldStartingIndex, @new = e.NewItems?.Cast<object?>().Select(Boxed).ToArray(), old = e.OldItems?.Cast<object?>().Select(Boxed).ToArray() };
    private static object Boxed(object? item) => item is SortDescription value ? Value(value) : new { unexpectedType = item?.GetType().FullName };
    private static object Value(SortDescription value) => new { value.PropertyName, direction = value.Direction.ToString(), value.IsSealed };
    private static object[] Items(SortDescriptionCollection collection) => collection.Select(Value).ToArray();
    private static object Capture(Action action) { try { action(); return new { error = (string?)null, parameter = (string?)null }; } catch (Exception error) { return new { error = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName }; } }
    private static int Print(object value) { Console.WriteLine(JsonSerializer.Serialize(value)); return 31; }
}
