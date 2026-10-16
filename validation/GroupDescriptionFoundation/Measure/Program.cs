using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

public static class GroupDescriptionMeasure
{
    private const int Count = 20000;
    private const int Warmup = 1000;
    private static object? sink;
    private static int number;

    public static int Retained()
    {
        var changing = new CurrentChangingEventArgs();
        var control = new TwoBoolControl();
        var property = DependencyProperty.Register("GroupRead", typeof(object), typeof(GroupDescriptionMeasure));
        var dependency = new DependencyObject();
        var sort = new SortDescription("Name", ListSortDirection.Ascending);
        var sorts = new SortDescriptionCollection { sort };
        var rows = new[]
        {
            Measure("retained-private-two-bool-constructor", () => sink = new TwoBoolControl()),
            Measure("retained-private-two-bool-read", () => number = control.Read()),
            Measure("retained-current-changing-constructor", () => sink = new CurrentChangingEventArgs()),
            Measure("retained-current-changing-read-write", () => { changing.Cancel = false; number = changing.IsCancelable ? 1 : 0; }),
            Measure("retained-sort-value", () => number = sort.PropertyName is null ? 0 : (int)sort.Direction),
            Measure("retained-sort-collection-constructor", () => sink = new SortDescriptionCollection()),
            Measure("retained-sort-existing-item", () => number = sorts[0].IsSealed ? 1 : 0),
            Measure("retained-dependency-constructor", () => sink = new DependencyObject()),
            Measure("retained-dependency-read", () => sink = dependency.GetValue(property)),
            Measure("positive-object", () => sink = new object()),
            Measure("positive-byte4096", () => sink = new byte[4096]),
        };
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "pre-product retained actor; current target measurements separate", rows, number, sinkHeld = sink is not null }));
        return sink is not null ? 31 : 1;
    }

    public static int Current()
    {
        var probe = new Probe();
        var names = probe.GroupNames;
        var sorts = probe.SortDescriptions;
        var first = new StableComparer();
        var second = new StableComparer();
        var args = new PropertyChangedEventArgs("Cached");
        var callbacks = 0;
        PropertyChangedEventHandler handler = (_, e) => { if (!ReferenceEquals(args, e)) throw new InvalidDataException("cached args changed"); callbacks++; };
        var left = new object();
        var rows = new List<object>
        {
            Measure("group-constructor-only", () => sink = new Probe()),
            Measure("group-constructor-first-names-read", () => sink = new Probe().GroupNames),
            Measure("group-constructor-first-sorts-read", () => sink = new Probe().SortDescriptions),
            Measure("group-names-warm-read", () => sink = probe.GroupNames),
            Measure("group-sorts-warm-read", () => sink = probe.SortDescriptions),
            Measure("group-serialization-empty", () => number = probe.ShouldSerializeGroupNames() || probe.ShouldSerializeSortDescriptions() ? 1 : 0),
            Measure("group-names-match-identical-preboxed", () => number = probe.NamesMatch(left, left) ? 1 : 0),
            Measure("group-custom-sort-same-reference", () => probe.CustomSort = first),
            Measure("group-custom-sort-alternate", () => probe.CustomSort = ReferenceEquals(probe.CustomSort, first) ? second : first),
            Measure("group-cached-notify-no-subscriber", () => probe.Raise(args)),
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        rows.Add(Measure("group-cached-notify-subscriber", () => probe.Raise(args)));
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        rows.Add(Measure("positive-object", () => sink = new object()));
        rows.Add(Measure("positive-byte4096", () => sink = new byte[4096]));
        var valid = callbacks == Count + Warmup && sink is not null && ReferenceEquals(names, probe.GroupNames) && ReferenceEquals(sorts, probe.SortDescriptions);
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "same pre-product actor; GroupDescription target costs only after implementation or admitted official oracle", rows, callbacks, valid, number }));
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

    private sealed class StableComparer : IComparer
    {
        public int Compare(object? x, object? y) => 0;
    }

    private sealed class TwoBoolControl
    {
        private bool first;
        private bool second;
        [MethodImpl(MethodImplOptions.NoInlining)]
        public TwoBoolControl() { first = true; second = false; }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public int Read() => first && !second ? 1 : 0;
    }
}
