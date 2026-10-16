using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
public static class SortDescriptionMeasure
{
    private const int Count = 20000;
    private static object? sink;
    private static int number;
    public static int Retained()
    {
        var dependency = new DependencyObject();
        var property = DependencyProperty.Register("RetainedSortMeasure", typeof(int), typeof(SortDescriptionMeasure), new PropertyMetadata(0));
        var args = new CurrentChangingEventArgs();
        var retained = new RetainedSort("Name", ListSortDirection.Ascending);
        var rows = new[] {
            Measure("retained-struct-constructor", () => { var value = new RetainedSort("Name", ListSortDirection.Descending); number = (int)value.Direction; }),
            Measure("retained-struct-read", () => number = retained.Name!.Length + (int)retained.Direction + (retained.IsSealed ? 1 : 0)),
            Measure("retained-currentchanging-constructor", () => sink = new CurrentChangingEventArgs()),
            Measure("retained-currentchanging-read-write", () => { args.Cancel = !args.Cancel; number = args.IsCancelable ? 1 : 0; }),
            Measure("retained-dependencyobject-constructor", () => sink = new DependencyObject()),
            Measure("retained-dependencyobject-read", () => number = (int)dependency.GetValue(property)),
            Measure("positive-object", () => sink = new object()),
            Measure("positive-byte4096", () => sink = new byte[4096]) };
        Console.WriteLine(JsonSerializer.Serialize(new { count = Count, rows, number, retainedSealed = retained.IsSealed, requiredOwner = typeof(CurrentChangingEventArgs).Assembly.Location }));
        return 31;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Current()
    {
        var value = new SortDescription("Name", ListSortDirection.Ascending);
        var equal = new SortDescription("Name", ListSortDirection.Ascending);
        object boxed = value;
        var collection = new SortDescriptionCollection { value };
        var rows = new[] {
            Measure("descriptor-constructor", () => { var current = new SortDescription("Name", ListSortDirection.Descending); number = (int)current.Direction; }),
            Measure("descriptor-read", () => number = value.PropertyName.Length + (int)value.Direction + (value.IsSealed ? 1 : 0)),
            Measure("descriptor-operator", () => number = value == equal ? 1 : 0),
            Measure("descriptor-hash", () => number = value.GetHashCode()),
            Measure("descriptor-preboxed-equals", () => number = value.Equals(boxed) ? 1 : 0),
            Measure("collection-constructor", () => sink = new SortDescriptionCollection()),
            Measure("collection-existing-item", () => number = collection[0].PropertyName.Length) };
        Console.WriteLine(JsonSerializer.Serialize(new { count = Count, rows, number, requiredOwner = typeof(SortDescription).Assembly.Location }));
        return 31;
    }
    private static object Measure(string name, Action action)
    {
        for (var i = 0; i < 1000; i++) action();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Count; i++) action();
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return new { name, bytes, operations = Count, bytesPerOperation = (double)bytes / Count };
    }
    private readonly struct RetainedSort(string? name, ListSortDirection direction)
    {
        public string? Name { get; } = name;
        public ListSortDirection Direction { get; } = direction;
        public bool IsSealed { get; } = false;
    }
}
public static class SortDescriptionState
{
    public static int Observe()
    {
        var original = new SortDescription(null!, ListSortDirection.Ascending);
        var collection = new SortDescriptionCollection();
        var notifications = new List<object>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) => notifications.Add(new { action = e.Action.ToString(), e.NewStartingIndex, e.OldStartingIndex, countAtCallback = collection.Count, newCount = e.NewItems?.Count, oldCount = e.OldItems?.Count });
        collection.Add(original);
        var stored = collection[0];
        var equality = original == stored;
        var storedMutation = Attempt(() => stored.PropertyName = "Changed");
        var invalidConstructor = Attempt(() => _ = new SortDescription("Name", (ListSortDirection)99));
        var invalidSetter = Attempt(() => original.Direction = (ListSortDirection)99);
        var sealedInvalidSetter = Attempt(() => stored.Direction = (ListSortDirection)99);
        collection[0] = new SortDescription("Other", ListSortDirection.Descending);
        collection.RemoveAt(0);
        collection.Clear();
        var empty = SortDescriptionCollection.Empty;
        var generic = (ICollection<SortDescription>)empty;
        var nongeneric = (IList)empty;
        var emptyAttempts = new[] { Attempt(() => empty.Add(original)), Attempt(empty.Clear), Attempt(() => _ = empty.Remove(original)), Attempt(() => nongeneric.Add(original)), Attempt(() => nongeneric.Clear()) };
        Console.WriteLine(JsonSerializer.Serialize(new { original.IsSealed, storedSealed = stored.IsSealed, equality, hashEqual = original.GetHashCode() == stored.GetHashCode(), storedMutation, invalidConstructor, invalidSetter, sealedInvalidSetter, directionAfterInvalid = original.Direction.ToString(), notifications, emptyCount = empty.Count, genericReadOnly = generic.IsReadOnly, nongenericReadOnly = nongeneric.IsReadOnly, nongenericFixedSize = nongeneric.IsFixedSize, emptyAttempts, requiredOwner = typeof(SortDescription).Assembly.Location }));
        return 31;
    }
    private static object Attempt(Action action)
    {
        try { action(); return new { threw = false, type = (string?)null, paramName = (string?)null }; }
        catch (Exception e) { return new { threw = true, type = e.GetType().FullName, paramName = (e as ArgumentException)?.ParamName }; }
    }
}
