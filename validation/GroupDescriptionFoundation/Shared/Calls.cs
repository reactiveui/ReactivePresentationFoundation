// UNRUN before-fixture proposal. Freeze and compile before any product authoring.
using System.Collections;
using System.ComponentModel;
using System.Globalization;

public static class GroupDescriptionFoundationCalls
{
    public static int Control()
    {
        var value = new SortDescription("Name", ListSortDirection.Ascending);
        var sorts = new SortDescriptionCollection { value };
        return !value.IsSealed && sorts[0].IsSealed && sorts.Count == 1 ? 31 : 1;
    }

    public static int DerivedDispatch()
    {
        var probe = new Probe();
        GroupDescription instance = probe;
        var payload = new object();
        var culture = CultureInfo.InvariantCulture;
        var result = instance.GroupNameFromItem(item: payload, level: 3, culture: culture);
        return ReferenceEquals(result, payload) && ReferenceEquals(probe.Item, payload)
            && probe.Level == 3 && ReferenceEquals(probe.Culture, culture) ? 31 : 1;
    }

    public static int InterfaceAndProtectedDispatch()
    {
        var probe = new Probe();
        INotifyPropertyChanged route = probe;
        object? sender = null;
        PropertyChangedEventArgs? received = null;
        var calls = 0;
        PropertyChangedEventHandler handler = (s, e) => { sender = s; received = e; calls++; };
        route.PropertyChanged += handler;
        var args = new PropertyChangedEventArgs("Probe");
        probe.Raise(args);
        route.PropertyChanged -= handler;
        probe.Raise(args);
        return calls == 1 && probe.AddCalls == 1 && probe.RemoveCalls == 1
            && ReferenceEquals(sender, probe) && ReferenceEquals(received, args) ? 31 : 1;
    }

    public static int OwnedCollections()
    {
        var probe = new Probe();
        var names = probe.GroupNames;
        var sorts = probe.SortDescriptions;
        var name = new object();
        names.Add(name);
        sorts.Add(new SortDescription("Name", ListSortDirection.Descending));
        return ReferenceEquals(names, probe.GroupNames) && ReferenceEquals(sorts, probe.SortDescriptions)
            && ReferenceEquals(names[0], name) && sorts[0].IsSealed ? 31 : 1;
    }

    private sealed class Probe : GroupDescription
    {
        public object? Item { get; private set; }
        public int Level { get; private set; }
        public CultureInfo? Culture { get; private set; }
        public int AddCalls { get; private set; }
        public int RemoveCalls { get; private set; }

#nullable disable annotations
        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
#nullable restore annotations
        {
            Item = item;
            Level = level;
            Culture = culture;
            return item;
        }

#nullable disable annotations
        protected override event PropertyChangedEventHandler PropertyChanged
#nullable restore annotations
        {
            add { AddCalls++; base.PropertyChanged += value; }
            remove { RemoveCalls++; base.PropertyChanged -= value; }
        }

        public void Raise(PropertyChangedEventArgs args) => base.OnPropertyChanged(args);
    }
}
