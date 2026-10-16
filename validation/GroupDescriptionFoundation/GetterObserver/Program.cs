// Neutral public-only follow-up: completion is not a presumed getter policy pass.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

public static class GroupDescriptionGetterObserver
{
    public static int GetterReset()
    {
        var probe = new Probe();
        var comparer = new StableComparer();
        var entered = false;
        SortDescriptionCollection? during = null;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, customAccepted = ReferenceEquals(probe.CustomSort, comparer), serialize = probe.ShouldSerializeSortDescriptions() });
            if (entered || e?.PropertyName != "SortDescriptions") return;
            entered = true;
            // The already accepted getter association is sampled before resetting it.
            during = probe.SortDescriptions;
            probe.CustomSort = comparer;
            probe.Trace.Add(new { tag = "reset-return", customAccepted = ReferenceEquals(probe.CustomSort, comparer), serialize = probe.ShouldSerializeSortDescriptions() });
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        SortDescriptionCollection? returned = null;
        var error = Capture(() => returned = probe.SortDescriptions);
        var beforeNextRead = new { customAccepted = ReferenceEquals(probe.CustomSort, comparer), serialize = probe.ShouldSerializeSortDescriptions(), returnedNull = returned is null, duringNull = during is null, sameDuringReturn = ReferenceEquals(during, returned) };
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        SortDescriptionCollection? next = null;
        var nextError = Capture(() => next = probe.SortDescriptions);
        return Print(new { entered, error, beforeNextRead, nextError, nextNull = next is null, nextCount = next?.Count, sameDuringNext = ReferenceEquals(during, next), sameReturnNext = ReferenceEquals(returned, next), customAccepted = ReferenceEquals(probe.CustomSort, comparer), probe.Trace });
    }

    public static int GetterNestedRead()
    {
        var probe = new Probe();
        var entered = false;
        SortDescriptionCollection? nested = null;
        SortDescriptionCollection? repeated = null;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, entered });
            if (entered || e?.PropertyName != "SortDescriptions") return;
            entered = true;
            nested = probe.SortDescriptions;
            repeated = probe.SortDescriptions;
            probe.Trace.Add(new { tag = "nested-reads-return", nestedNull = nested is null, sameRepeated = ReferenceEquals(nested, repeated) });
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        SortDescriptionCollection? returned = null;
        var error = Capture(() => returned = probe.SortDescriptions);
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        SortDescriptionCollection? current = null;
        var nextError = Capture(() => current = probe.SortDescriptions);
        return Print(new { entered, error, nextError, returnedNull = returned is null, sameNestedReturn = ReferenceEquals(nested, returned), sameRepeated = ReferenceEquals(nested, repeated), sameCurrent = ReferenceEquals(returned, current), count = returned?.Count, probe.Trace });
    }

    public static int GetterNotificationFailure()
    {
        var probe = new Probe();
        var expected = new InvalidOperationException("first-getter-notification");
        var entered = false;
        PropertyChangedEventHandler handler = (_, e) =>
        {
            probe.Trace.Add(new { tag = "owner", name = e?.PropertyName, entered });
            if (entered || e?.PropertyName != "SortDescriptions") return;
            entered = true;
            throw expected;
        };
        ((INotifyPropertyChanged)probe).PropertyChanged += handler;
        SortDescriptionCollection? returned = null;
        Exception? failure = null;
        try { returned = probe.SortDescriptions; } catch (Exception error) { failure = error; }
        var beforeRetry = new { serialize = probe.ShouldSerializeSortDescriptions(), returnedNull = returned is null };
        ((INotifyPropertyChanged)probe).PropertyChanged -= handler;
        SortDescriptionCollection? next = null;
        var nextError = Capture(() => next = probe.SortDescriptions);
        SortDescriptionCollection? repeated = null;
        var repeatedError = Capture(() => repeated = probe.SortDescriptions);
        return Print(new { entered, sameExpected = ReferenceEquals(failure, expected), error = failure?.GetType().FullName, beforeRetry, nextError, repeatedError, nextNull = next is null, count = next?.Count, sameRepeated = ReferenceEquals(next, repeated), probe.Trace });
    }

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
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
#nullable restore annotations
        { Trace.Add(new { tag = "virtual-on", name = e?.PropertyName }); base.OnPropertyChanged(e); }
    }
}
