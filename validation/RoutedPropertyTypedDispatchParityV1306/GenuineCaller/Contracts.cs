using System.Windows;

public static class RoutedPropertyTypedDispatchReferenceCaller
{
    private static readonly RoutedEvent Event = EventManager.RegisterRoutedEvent("TypedDispatchV1306", RoutingStrategy.Bubble, typeof(RoutedPropertyChangedEventHandler<int>), typeof(RoutedPropertyTypedDispatchReferenceCaller));
    public static void Verify() { Construction(); Dispatch(); ReferenceDispatch(); RoutedDispatch(); }
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Construction()
    {
        var simple = new RoutedPropertyChangedEventArgs<int>(-3, 7);
        Check(simple.OldValue == -3 && simple.NewValue == 7 && simple.RoutedEvent is null && simple.Source is null && simple.OriginalSource is null && !simple.Handled, "two-argument initial state");
        var args = new Probe<int>(-3, 7, Event);
        Check(ReferenceEquals(args.RoutedEvent, Event) && args.OldValue == -3 && args.NewValue == 7, "event constructor");
        var source = new object(); args.Source = source; args.Handled = true;
        Check(ReferenceEquals(args.Source, source) && ReferenceEquals(args.OriginalSource, source) && args.Handled, "inherited state");
        args.Source = new object(); Check(ReferenceEquals(args.OriginalSource, source), "original source retained");
    }
    public static void Dispatch()
    {
        var args = new Probe<int>(1, 2, null!); var target = new object(); var calls = 0;
        RoutedPropertyChangedEventHandler<int> first = (sender, e) => { Check(ReferenceEquals(sender, target) && ReferenceEquals(e, args) && e.OldValue == 1 && e.NewValue == 2, "typed sender/args/value identity"); calls++; e.Handled = true; };
        RoutedPropertyChangedEventHandler<int> second = (_, e) => { Check(calls == 1 && e.Handled, "multicast order/state"); calls++; };
        args.Dispatch(first + second, target); Check(calls == 2, "multicast count");
        args.Dispatch(new RoutedPropertyChangedEventHandler<int>((sender, e) => Check(sender is null && ReferenceEquals(e, args) && e.Source is null && e.OriginalSource is null, "null sender/source/event forwarded")), null!);
        Expect<InvalidCastException>(() => args.Dispatch(new RoutedEventHandler((_, _) => { }), target));
        Expect<InvalidCastException>(() => args.Dispatch(new RoutedPropertyChangedEventHandler<string>((_, _) => { }), target));
        Expect<NullReferenceException>(() => args.Dispatch(null!, target));
        var failure = new ApplicationException("sentinel"); calls = 0;
        RoutedPropertyChangedEventHandler<int> throwing = (_, _) => { calls++; throw failure; };
        RoutedPropertyChangedEventHandler<int> unreachable = (_, _) => calls += 100;
        try { args.Dispatch(throwing + unreachable, target); throw new InvalidOperationException("missing error"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure) && calls == 1, "unwrapped exception stops multicast"); }
    }
    public static void ReferenceDispatch()
    {
        var oldValue = new object(); var newValue = new object(); var args = new Probe<object>(oldValue, newValue, null!);
        args.Dispatch(new RoutedPropertyChangedEventHandler<object>((sender, e) => Check(sender is null && ReferenceEquals(e, args) && ReferenceEquals(e.OldValue, oldValue) && ReferenceEquals(e.NewValue, newValue), "reference values and null target")), null!);
        var nullable = new Probe<string?>(null, "next", null!);
        nullable.Dispatch(new RoutedPropertyChangedEventHandler<string?>((_, e) => Check(e.OldValue is null && e.NewValue == "next", "nullable reference values")), new object());
        Expect<InvalidCastException>(() => args.Dispatch(new RoutedPropertyChangedEventHandler<int>((_, _) => { }), null!));
        Expect<NullReferenceException>(() => args.Dispatch(null!, null!));
    }
    public static void RoutedDispatch()
    {
        var element = new UIElement(); var args = new RoutedPropertyChangedEventArgs<int>(4, 9, Event); var calls = 0;
        RoutedPropertyChangedEventHandler<int> handler = (sender, e) => { Check(ReferenceEquals(sender, element) && ReferenceEquals(e, args) && ReferenceEquals(e.Source, element) && ReferenceEquals(e.OriginalSource, element), "real routed typed dispatch identity"); calls++; e.Handled = true; };
        element.AddHandler(Event, handler);
        element.RaiseEvent(args); Check(calls == 1 && args.Handled, "real routed dispatch count/state");
        element.RemoveHandler(Event, handler); args.Handled = false; element.RaiseEvent(args); Check(calls == 1, "removed typed handler");
    }
    private static void Expect<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class Probe<T> : RoutedPropertyChangedEventArgs<T>
    {
        public Probe(T oldValue, T newValue, RoutedEvent routedEvent) : base(oldValue, newValue, routedEvent) { }
        public void Dispatch(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
