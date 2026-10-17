using System.Collections;
using System.Windows;
using System.Windows.Controls;

public static class SelectionChangedEventArgsReferenceCaller
{
    private static readonly RoutedEvent Event = EventManager.RegisterRoutedEvent("SelectionChangedParityV1260", RoutingStrategy.Bubble, typeof(SelectionChangedEventHandler), typeof(SelectionChangedEventArgsReferenceCaller));
    public static void Verify() { Construction(); Validation(); Dispatch(); }
    public static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Construction()
    {
        var item = new object();
        var removed = new ArrayList { item, null, item };
        var added = new ArrayList { "added", 42 };
        var args = new Probe(Event, removed, added);
        Check(ReferenceEquals(args.RoutedEvent, Event) && args.Source is null && args.OriginalSource is null && !args.Handled, "initial routed state");
        Check(args.RemovedItems.Count == 3 && ReferenceEquals(args.RemovedItems[0], item) && args.RemovedItems[1] is null && ReferenceEquals(args.RemovedItems[2], item), "removed snapshot ordering/identity");
        Check((string)args.AddedItems[0]! == "added" && (int)args.AddedItems[1]! == 42, "added snapshot ordering");
        removed.Clear(); added[0] = "changed";
        Check(args.RemovedItems.Count == 3 && (string)args.AddedItems[0]! == "added", "copies inputs");
        Check(args.RemovedItems.IsFixedSize && !args.RemovedItems.IsReadOnly && args.AddedItems.IsFixedSize && !args.AddedItems.IsReadOnly, "canonical mutable fixed-size arrays");
        args.RemovedItems[0] = "replaced"; args.AddedItems[0] = item;
        Check((string)args.RemovedItems[0]! == "replaced" && ReferenceEquals(args.AddedItems[0], item), "array slots mutable");
        Expect<NotSupportedException>(() => args.RemovedItems.Add(item));
        Expect<NotSupportedException>(() => args.AddedItems.RemoveAt(0));
        Check(ReferenceEquals(args.AddedItems, args.AddedItems) && ReferenceEquals(args.RemovedItems, args.RemovedItems), "stable snapshots");
        var empty = new Probe(Event, Array.Empty<object>(), Array.Empty<object>());
        Check(empty.AddedItems.Count == 0 && empty.RemovedItems.Count == 0, "empty snapshots");
        var source = new object(); args.Source = source; args.Handled = true;
        Check(ReferenceEquals(args.Source, source) && ReferenceEquals(args.OriginalSource, source) && args.Handled, "inherited routed state");
        args.Source = new object(); Check(ReferenceEquals(args.OriginalSource, source), "original source retained");
    }
    public static void Validation()
    {
        Null("id", () => new SelectionChangedEventArgs(null!, null!, null!));
        Null("removedItems", () => new SelectionChangedEventArgs(Event, null!, null!));
        Null("addedItems", () => new SelectionChangedEventArgs(Event, new ArrayList(), null!));
    }
    public static void Dispatch()
    {
        var args = new Probe(Event, new ArrayList(), new ArrayList());
        var target = new object(); var calls = 0;
        SelectionChangedEventHandler first = (sender, e) => { Check(ReferenceEquals(sender, target) && ReferenceEquals(e, args), "typed delegate identities"); calls++; e.Handled = true; };
        SelectionChangedEventHandler second = (sender, e) => { Check(calls == 1 && e.Handled, "multicast ordering"); calls++; };
        args.Dispatch(first + second, target); Check(calls == 2, "multicast count");
        args.Dispatch(new SelectionChangedEventHandler((sender, e) => Check(sender is null && ReferenceEquals(e, args), "null target forwarded")), null!);
        Expect<InvalidCastException>(() => args.Dispatch(new RoutedEventHandler((_, _) => { }), target));
        Expect<NullReferenceException>(() => args.Dispatch(null!, target));
        var failure = new ApplicationException("handler");
        try { args.Dispatch(new SelectionChangedEventHandler((_, _) => throw failure), target); throw new InvalidOperationException("expected handler failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "handler exception unwrapped"); }
    }
    private static void Null(string name, Action action) { try { action(); throw new InvalidOperationException("expected null argument"); } catch (ArgumentNullException error) { Check(error.ParamName == name, "null parameter/order " + name); } }
    private static void Expect<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class Probe : SelectionChangedEventArgs
    {
        public Probe(RoutedEvent id, IList removedItems, IList addedItems) : base(id, removedItems, addedItems) { }
        public void Dispatch(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
