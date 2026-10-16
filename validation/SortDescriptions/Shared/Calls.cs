using System;
using System.ComponentModel;
using System.Collections.Specialized;

// Uncompiled admission draft only. Freeze a genuine-reference binary and compile
// this same physical source through the actual RPF SDK before authoring products.
public static class SortDescriptionFoundationCalls
{
    public static int Control()
    {
        var args = new CurrentChangingEventArgs();
        args.Cancel = true;
        return args.IsCancelable && args.Cancel ? 31 : 0;
    }

    public static int ValueContract()
    {
        var value = new SortDescription(propertyName: "Name", direction: ListSortDirection.Ascending);
        var same = new SortDescription("Name", ListSortDirection.Ascending);
        return value.PropertyName == "Name" && value.Direction == ListSortDirection.Ascending &&
            !value.IsSealed && value == same && !(value != same) && value.Equals(same) ? 31 : 0;
    }

    public static int CollectionContract()
    {
        var collection = new SortDescriptionCollection();
        var count = 0;
        NotifyCollectionChangedEventArgs? observed = null;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) => { count++; observed = e; };
        var value = new SortDescription("Name", ListSortDirection.Descending);
        collection.Add(value);
        return collection.Count == 1 && collection[0].PropertyName == "Name" &&
            count == 1 && observed?.Action == NotifyCollectionChangedAction.Add &&
            observed.NewStartingIndex == 0 ? 31 : 0;
    }

    public static int ImmutableEmptyContract()
    {
        var empty = SortDescriptionCollection.Empty;
        try { empty.Add(new SortDescription("Name", ListSortDirection.Ascending)); }
        catch (NotSupportedException) { return empty.Count == 0 ? 31 : 0; }
        return 0;
    }
}
