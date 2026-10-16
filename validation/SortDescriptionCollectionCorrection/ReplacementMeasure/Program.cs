using System.Collections.Specialized;
using System.ComponentModel;
using System.Text.Json;

public static class SortDescriptionReplacementMeasure
{
    private const int Count = 20000;
    private const int Warmup = 1000;
    private static object? sink;

    public static int Observe()
    {
        var collection = new SortDescriptionCollection { new("A", ListSortDirection.Ascending), new("B", ListSortDirection.Descending) };
        var first = new SortDescription("A", ListSortDirection.Ascending);
        var alternate = new SortDescription("C", ListSortDirection.Descending);
        var valid = true;
        var callbacks = 0;
        var replacements = 0;
        var removals = 0;
        var additions = 0;
        NotifyCollectionChangedEventHandler handler = (sender, e) =>
        {
            callbacks++;
            valid &= ReferenceEquals(sender, collection) && collection.Count == 2 && collection[0].IsSealed && collection[1].PropertyName == "B";
            if (e.Action == NotifyCollectionChangedAction.Replace)
            {
                replacements++;
                valid &= e.NewStartingIndex == 0 && e.OldStartingIndex == 0 && e.NewItems is { Count: 1 } && e.NewItems[0] is SortDescription current && current.IsSealed && current.PropertyName == collection[0].PropertyName && e.OldItems is { Count: 1 } && e.OldItems[0] is SortDescription old && old.IsSealed;
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove)
            {
                removals++;
                valid &= e.OldStartingIndex == 0 && e.NewStartingIndex == -1 && e.NewItems is null && e.OldItems is { Count: 1 } && e.OldItems[0] is SortDescription old && old.IsSealed;
            }
            else if (e.Action == NotifyCollectionChangedAction.Add)
            {
                additions++;
                valid &= e.NewStartingIndex == 0 && e.OldStartingIndex == -1 && e.OldItems is null && e.NewItems is { Count: 1 } && e.NewItems[0] is SortDescription current && current.IsSealed && current.PropertyName == collection[0].PropertyName;
            }
            else valid = false;
        };
        void Replace() => collection[0] = collection[0].PropertyName == "A" ? alternate : first;
        var unsubscribed = Measure("replacement-unsubscribed", Replace);
        ((INotifyCollectionChanged)collection).CollectionChanged += handler;
        var subscribed = Measure("replacement-subscribed", Replace);
        ((INotifyCollectionChanged)collection).CollectionChanged -= handler;
        var objectControl = Measure("positive-object", () => sink = new object());
        var arrayControl = Measure("positive-byte4096", () => sink = new byte[4096]);
        var acceptedProtocol = callbacks == Count + Warmup && replacements == callbacks && removals == 0 && additions == 0
            || callbacks == 2 * (Count + Warmup) && replacements == 0 && removals == Count + Warmup && additions == Count + Warmup;
        valid &= acceptedProtocol && !first.IsSealed && !alternate.IsSealed && sink is not null;
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Frozen before correction; same actor compares measured Replace or paired Remove/Add without treating either as canonical by marker alone", rows = new[] { unsubscribed, subscribed, objectControl, arrayControl }, valid, callbacks, replacements, removals, additions, operations = Count, warmup = Warmup, requiredOwner = typeof(SortDescriptionCollection).Assembly.Location }));
        return valid ? 31 : 1;
    }

    private static object Measure(string name, Action action)
    {
        for (var index = 0; index < Warmup; index++) action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Count; index++) action();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, bytes, operations = Count, bytesPerOperation = (double)bytes / Count };
    }
}
