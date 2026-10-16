// Source-only fixed target protocol. Must compile/freeze against public references BEFORE candidate product build.
// The original pre-product GroupDescriptionMeasure actor remains unchanged.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

public static class GroupDescriptionFixedMeasure
{
    private const int Count = 20000;
    private const int Warmup = 1000;
    private static object? sink;
    private static int number;

    public static int Observe()
    {
        var probe = new Probe();
        var cold = new Probe();
        var names = probe.GroupNames;
        var originalSorts = probe.SortDescriptions;
        var first = new CountingComparer();
        var second = new CountingComparer();
        var args = new PropertyChangedEventArgs("Cached");
        var callbacks = 0;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            if (!ReferenceEquals(e, args)) throw new InvalidDataException("The original cached argument changed.");
            callbacks++;
        };
        var identityName = new object();
        var rows = new List<object>
        {
            Measure("group-constructor-only", () => sink = new Probe()),
            Measure("group-constructor-and-serialization", () =>
            {
                var value = new Probe();
                number = value.ShouldSerializeGroupNames() || value.ShouldSerializeSortDescriptions() ? 1 : 0;
                sink = value;
            }),
            Measure("group-constructor-first-names-read", () => sink = new Probe().GroupNames),
            Measure("group-constructor-first-sorts-read", () => sink = new Probe().SortDescriptions),
            Measure("group-names-warm-read", () => sink = probe.GroupNames),
            Measure("group-sorts-warm-read-before-reset", () => sink = probe.SortDescriptions),
            Measure("group-serialization-uninitialized", () => number = cold.ShouldSerializeGroupNames() || cold.ShouldSerializeSortDescriptions() ? 1 : 0),
            Measure("group-names-match-identical-preboxed", () => number = probe.NamesMatch(identityName, identityName) ? 1 : 0),
            Measure("group-custom-sort-same-reference", () => probe.CustomSort = first),
            Measure("group-custom-sort-alternate", () => probe.CustomSort = ReferenceEquals(probe.CustomSort, first) ? second : first),
            Measure("group-cached-notify-no-subscriber", () => probe.Raise(args)),
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        rows.Add(Measure("group-cached-notify-subscriber", () => probe.Raise(args)));
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        rows.Add(Measure("positive-object", () => sink = new object()));
        rows.Add(Measure("positive-byte4096", () => sink = new byte[4096]));
        // Validation runs after the measured counters. A correct reset makes the original alias DETACHED.
        var currentSorts = probe.SortDescriptions;
        var valid = callbacks == Count + Warmup && sink is not null && names is not null && originalSorts is not null && currentSorts is not null
            && ReferenceEquals(names, probe.GroupNames) && !ReferenceEquals(originalSorts, currentSorts) && currentSorts.Count == 0
            && probe.CustomSort is not null && first.Calls == 0 && second.Calls == 0 && !cold.ShouldSerializeGroupNames() && !cold.ShouldSerializeSortDescriptions();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            scope = "Fixed target actor frozen before candidate compile; no original stable-alias assumption after CustomSort reset",
            rows, callbacks, valid, number, initialAliasDetached = !ReferenceEquals(originalSorts, currentSorts), comparerCallbacks = first.Calls + second.Calls,
            operations = Count, warmup = Warmup,
        }));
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

    private sealed class Probe : GroupDescription
    {
#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
#nullable restore annotations
            => item;
        public void Raise(PropertyChangedEventArgs args) => OnPropertyChanged(args);
    }

    private sealed class CountingComparer : IComparer
    {
        public int Calls { get; private set; }
        public int Compare(object? x, object? y) { Calls++; return 0; }
        public override bool Equals(object? obj) { Calls++; return ReferenceEquals(this, obj); }
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);
    }
}
