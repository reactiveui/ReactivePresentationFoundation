using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

// Authored after the candidate. These are explicitly post-only warmed mutation costs,
// not a reconstructed before baseline; the original pre-edit actor stays immutable.
public static class SortDescriptionMutationMeasure
{
    private const int Warm = 1000;
    private const int Count = 20000;
    private static object? sink;
    public static int Run()
    {
        var first = new SortDescription("Name", ListSortDirection.Ascending);
        var next = new SortDescription("Other", ListSortDirection.Descending);
        var replacement = new SortDescriptionCollection { first };
        var removal = new SortDescriptionCollection();
        var valueRemoval = new SortDescriptionCollection();
        var clearing = new SortDescriptionCollection();
        var emptyClear = new SortDescriptionCollection();
        var observed = new SortDescriptionCollection();
        var observedReplacement = new SortDescriptionCollection { first };
        var counter = new Counter();
        ((INotifyCollectionChanged)observed).CollectionChanged += counter.Changed;
        ((INotifyCollectionChanged)observedReplacement).CollectionChanged += counter.Changed;
        var rows = new[] {
            Measure("bcl-collection-constructor-control", () => sink = new Collection<SortDescription>()),
            Measure("replace-without-subscriber", () => replacement[0] = next),
            Measure("add-removeAt-without-subscriber", () => { removal.Add(first); removal.RemoveAt(0); }),
            Measure("add-removeValue-without-subscriber", () => { valueRemoval.Add(first); if (!valueRemoval.Remove(first)) throw new InvalidOperationException("Value removal failed."); }),
            Measure("add-clear-without-subscriber", () => { clearing.Add(first); clearing.Clear(); }),
            Measure("empty-clear-without-subscriber", emptyClear.Clear),
            Measure("add-removeAt-with-subscriber", () => { observed.Add(first); observed.RemoveAt(0); }),
            Measure("replace-with-subscriber", () => observedReplacement[0] = next),
            Measure("positive-object", () => sink = new object()),
            Measure("positive-byte4096", () => sink = new byte[4096]) };
        var valid = counter.Valid && counter.Calls == (Warm + Count) * 3 && replacement[0].IsSealed && replacement[0].PropertyName == "Other" && removal.Count == 0 && valueRemoval.Count == 0 && clearing.Count == 0 && emptyClear.Count == 0 && observed.Count == 0 && observedReplacement[0].IsSealed;
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Post-only warmed steady-state mutation actor; authored after candidate, no before/native/CPU comparison", valid, managedStructBytes = Unsafe.SizeOf<SortDescription>(), counter.Calls, rows, warmup = Warm, operations = Count, requiredOwner = typeof(SortDescription).Assembly.Location }));
        return valid ? 31 : 0;
    }
    private static object Measure(string name, Action action)
    {
        for (var index = 0; index < Warm; index++) action();
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Count; index++) action();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        return new { name, bytes, bytesPerOperation = (double)bytes / Count };
    }
    private sealed class Counter
    {
        public bool Valid { get; private set; } = true;
        public int Calls { get; private set; }
        public void Changed(object? sender, NotifyCollectionChangedEventArgs e)
        {
            Calls++;
            Valid &= sender is SortDescriptionCollection;
            if (e.NewItems is { } added) Valid &= added.Count == 1 && added[0] is SortDescription { IsSealed: true };
            if (e.OldItems is { } removed) Valid &= removed.Count == 1 && removed[0] is SortDescription { IsSealed: true };
        }
    }
}
