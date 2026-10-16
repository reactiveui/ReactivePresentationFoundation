using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

public static class SortDescriptionCorrectionCalls
{
    public static int Control()
    {
        var input = new SortDescription("A", ListSortDirection.Ascending);
        var collection = new SortDescriptionCollection { input };
        return !input.IsSealed && collection[0].IsSealed && collection.Count == 1 ? 31 : 1;
    }

    public static int PairedReplacement() => Pair(false) ? 31 : 1;
    public static int EqualReplacement() => Pair(true) ? 31 : 1;
    public static int CallbackBoundaries() => ThrowsAfterAcceptance() && RefreshesSubscribers() && PreservesNestedStorage() ? 31 : 1;
    public static int EmptyContract() => EmptyMatches(SortDescriptionCollection.Empty) ? 31 : 1;
    public static int EmptyDesignControl() => EmptyMatches(new EmptyControl()) ? 31 : 1;

    private static bool Pair(bool equal)
    {
        var collection = Start();
        var name = equal ? "A" : "C";
        var direction = equal ? ListSortDirection.Ascending : ListSortDirection.Descending;
        var item = new SortDescription(name, direction);
        var events = new List<NotifyCollectionChangedEventArgs>();
        var accepted = true;
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) =>
        {
            accepted &= ReferenceEquals(sender, collection) && collection.Count == 2 && collection[0].PropertyName == name && collection[0].Direction == direction && collection[0].IsSealed && collection[1].PropertyName == "B";
            events.Add(e);
        };
        collection[0] = item;
        return !item.IsSealed && accepted && events.Count == 2
            && events[0].Action == NotifyCollectionChangedAction.Remove && events[0].OldStartingIndex == 0 && events[0].NewStartingIndex == -1
            && events[0].OldItems is { Count: 1 } oldItems && oldItems[0] is SortDescription old && old.PropertyName == "A" && old.IsSealed && events[0].NewItems is null
            && events[1].Action == NotifyCollectionChangedAction.Add && events[1].NewStartingIndex == 0 && events[1].OldStartingIndex == -1
            && events[1].NewItems is { Count: 1 } newItems && newItems[0] is SortDescription current && current.PropertyName == name && current.IsSealed && events[1].OldItems is null;
    }

    private static bool ThrowsAfterAcceptance()
    {
        var collection = Start();
        var expected = new InvalidOperationException("remove-sentinel");
        var first = 0;
        var second = 0;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) => { first++; if (e.Action == NotifyCollectionChangedAction.Remove) throw expected; };
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => second++;
        Exception? failure = null;
        try { collection[0] = new("C", ListSortDirection.Descending); } catch (Exception error) { failure = error; }
        return ReferenceEquals(failure, expected) && first == 1 && second == 0 && collection.Count == 2 && collection[0].PropertyName == "C" && collection[0].IsSealed;
    }

    private static bool RefreshesSubscribers()
    {
        var collection = Start();
        var trace = new List<string>();
        var changed = false;
        NotifyCollectionChangedEventHandler second = (_, e) => trace.Add("second:" + e.Action);
        NotifyCollectionChangedEventHandler added = (_, e) => trace.Add("added:" + e.Action);
        NotifyCollectionChangedEventHandler? first = null;
        first = (_, e) =>
        {
            trace.Add("first:" + e.Action);
            if (changed || e.Action != NotifyCollectionChangedAction.Remove) return;
            changed = true;
            ((INotifyCollectionChanged)collection).CollectionChanged -= first;
            ((INotifyCollectionChanged)collection).CollectionChanged -= second;
            ((INotifyCollectionChanged)collection).CollectionChanged += added;
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += first;
        ((INotifyCollectionChanged)collection).CollectionChanged += second;
        collection[0] = new("C", ListSortDirection.Descending);
        return changed && trace.SequenceEqual(new[] { "first:Remove", "second:Remove", "added:Add" });
    }

    private static bool PreservesNestedStorage()
    {
        var collection = Start();
        var entered = false;
        var outerPayloadAfterNested = false;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            if (!entered && e.Action == NotifyCollectionChangedAction.Remove)
            { entered = true; collection[0] = new("Nested", ListSortDirection.Ascending); }
            if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems?[0] is SortDescription payload && payload.PropertyName == "Outer")
                outerPayloadAfterNested = collection[0].PropertyName == "Nested";
        };
        collection[0] = new("Outer", ListSortDirection.Descending);
        return entered && outerPayloadAfterNested && collection[0].PropertyName == "Nested" && collection[0].IsSealed;
    }

    private static bool EmptyMatches(SortDescriptionCollection collection)
    {
        var generic = (IList<SortDescription>)collection;
        var nongeneric = (IList)collection;
        var calls = 0;
        NotifyCollectionChangedEventHandler handler = (_, _) => calls++;
        ((INotifyCollectionChanged)collection).CollectionChanged += handler;
        var item = new SortDescription("A", ListSortDirection.Ascending);
        try
        {
            return !generic.IsReadOnly && nongeneric.IsReadOnly && nongeneric.IsFixedSize && collection.Count == 0
                && Throws<NotSupportedException>(() => collection.Add(item)) && Throws<NotSupportedException>(() => collection.Insert(0, item))
                && Throws<ArgumentOutOfRangeException>(() => collection[0] = item, "index") && Throws<ArgumentOutOfRangeException>(() => collection.RemoveAt(0), "index")
                && !collection.Remove(item) && Throws<NotSupportedException>(collection.Clear)
                && Throws<NotSupportedException>(() => generic.Add(item)) && Throws<NotSupportedException>(() => nongeneric.Add(item))
                && Throws<ArgumentException>(() => nongeneric.Add(new object()), "value") && calls == 0 && !item.IsSealed;
        }
        finally { ((INotifyCollectionChanged)collection).CollectionChanged -= handler; }
    }

    private static bool Throws<T>(Action action, string? parameter = null) where T : Exception
    { try { action(); return false; } catch (Exception error) { return error.GetType() == typeof(T) && (parameter is null || (error as ArgumentException)?.ParamName == parameter); } }
    private static SortDescriptionCollection Start() => new() { new("A", ListSortDirection.Ascending), new("B", ListSortDirection.Descending) };

    // Client-only BCL composition control, not an RPF implementation or new public API.
    private sealed class EmptyControl : SortDescriptionCollection, IList
    {
        bool IList.IsReadOnly => true;
        bool IList.IsFixedSize => true;
        protected override void InsertItem(int index, SortDescription item) => throw new NotSupportedException();
        protected override void ClearItems() => throw new NotSupportedException();
    }
}
