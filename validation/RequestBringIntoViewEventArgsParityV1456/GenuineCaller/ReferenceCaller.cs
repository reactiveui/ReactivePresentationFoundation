using System.Reflection;
using System.Windows;

public static class RequestBringIntoViewReferenceCaller
{
    private static readonly ConstructorInfo Constructor = typeof(RequestBringIntoViewEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(DependencyObject), typeof(Rect) }, null)!;
    private static readonly MethodInfo DispatchMethod = typeof(RequestBringIntoViewEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static RequestBringIntoViewEventArgs New(DependencyObject? target, Rect rect) => (RequestBringIntoViewEventArgs)Constructor.Invoke(new object?[] { target, rect });
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); Route(); }
    public static void Construction()
    {
        Check(!typeof(RequestBringIntoViewEventArgs).IsSealed && typeof(RequestBringIntoViewEventArgs).BaseType == typeof(RoutedEventArgs), "nonsealed routed args");
        Check(Constructor.IsAssembly && typeof(RequestBringIntoViewEventArgs).GetConstructors().Length == 0, "internal-only constructor");
        Check(Constructor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "target", "targetRect" }), "canonical constructor parameter names");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && !DispatchMethod.IsFinal && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override slot");
        var nullable = new NullabilityInfoContext();
        Check(nullable.Create(Constructor.GetParameters()[0]).ReadState == NullabilityState.Unknown, "oblivious target parameter");
        foreach (var name in new[] { "TargetObject", "TargetRect" })
            Check(typeof(RequestBringIntoViewEventArgs).GetProperty(name)!.SetMethod is null, "read-only getter " + name);
        Check(nullable.Create(typeof(RequestBringIntoViewEventArgs).GetProperty("TargetObject")!).ReadState == NullabilityState.Unknown, "oblivious target getter");
        var targetField = typeof(RequestBringIntoViewEventArgs).GetField("_target", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var rectField = typeof(RequestBringIntoViewEventArgs).GetField("_rcTarget", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check(targetField.IsPrivate && !targetField.IsInitOnly && targetField.FieldType == typeof(DependencyObject), "canonical target field");
        Check(rectField.IsPrivate && !rectField.IsInitOnly && rectField.FieldType == typeof(Rect), "canonical rectangle field");
        Check(nullable.Create(targetField).ReadState == NullabilityState.Unknown, "oblivious target field");
        foreach (var parameter in DispatchMethod.GetParameters())
            Check(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "oblivious dispatch parameter");
        var invoke = typeof(RequestBringIntoViewEventHandler).GetMethod("Invoke")!;
        Check(invoke.ReturnType == typeof(void) && invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "delegate contract");
        foreach (var parameter in invoke.GetParameters())
            Check(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "oblivious delegate parameter");
        var rectangles = new[] { default(Rect), new Rect(-3, -4, 5, 6), Rect.Empty, new Rect(double.NaN, double.NegativeInfinity, double.PositiveInfinity, double.NaN) };
        foreach (var target in new DependencyObject?[] { null, new DependencyObject() })
        foreach (var rect in rectangles)
        {
            var value = New(target, rect);
            Check(ReferenceEquals(value.TargetObject, target) && value.TargetRect.Equals(rect), "constructor preserves null/identity and rectangle values");
            Check(value.RoutedEvent is null && value.Source is null && value.OriginalSource is null && !value.Handled, "default routed state");
            value.Source = new object(); value.Handled = true;
            Check(ReferenceEquals(value.TargetObject, target) && value.TargetRect.Equals(rect), "target independent of routed state");
        }
    }
    public static void Dispatch()
    {
        var value = New(new DependencyObject(), Rect.Empty);
        var dispatch = DispatchMethod.CreateDelegate<Action<RequestBringIntoViewEventArgs, Delegate, object?>>();
        var target = new object(); var calls = 0;
        RequestBringIntoViewEventHandler first = (sender, e) => { Check(ReferenceEquals(sender, target) && ReferenceEquals(e, value), "actual target/args identities"); calls++; e.Handled = true; };
        RequestBringIntoViewEventHandler second = (_, e) => { Check(calls == 1 && e.Handled, "multicast order and state"); calls++; };
        dispatch(value, first + second, target); Check(calls == 2, "multicast count");
        dispatch(value, new RequestBringIntoViewEventHandler((sender, e) => Check(sender is null && ReferenceEquals(e, value), "null sender preserved")), null);
        Expect<NullReferenceException>(() => dispatch(value, null!, target));
        Expect<InvalidCastException>(() => dispatch(value, new RoutedEventHandler((_, _) => { }), target));
        Expect<InvalidCastException>(() => dispatch(value, new EventHandler<RequestBringIntoViewEventArgs>((_, _) => { }), null));
        var failure = new ApplicationException("handler failure");
        RequestBringIntoViewEventHandler throwing = (_, _) => throw failure;
        RequestBringIntoViewEventHandler unreachable = (_, _) => throw new InvalidOperationException("multicast continued after failure");
        try { dispatch(value, throwing + unreachable, target); throw new InvalidOperationException("expected handler failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "handler error identity unwrapped"); }
    }
    public static void Route()
    {
        var element = new UIElement(); var target = new DependencyObject(); var rect = new Rect(1, 2, 3, 4);
        var routedEvent = EventManager.RegisterRoutedEvent("RequestBringIntoViewV1456" + Guid.NewGuid().ToString("N"), RoutingStrategy.Direct, typeof(RequestBringIntoViewEventHandler), typeof(RequestBringIntoViewReferenceCaller));
        var value = New(target, rect); value.RoutedEvent = routedEvent;
        var calls = 0;
        RequestBringIntoViewEventHandler handler = (sender, e) => { Check(ReferenceEquals(sender, element) && ReferenceEquals(e, value) && ReferenceEquals(e.TargetObject, target) && e.TargetRect.Equals(rect), "route dispatch identities and rectangle"); calls++; };
        element.AddHandler(routedEvent, handler);
        element.RaiseEvent(value);
        Check(calls == 1, "route invokes typed override");
        element.RemoveHandler(routedEvent, handler);
        element.RaiseEvent(value); Check(calls == 1, "removed handler stays removed");
        var failure = new ApplicationException("routed handler failure");
        RequestBringIntoViewEventHandler throwing = (_, _) => throw failure;
        element.AddHandler(routedEvent, throwing);
        try { element.RaiseEvent(value); throw new InvalidOperationException("expected route failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "route exception unwrapped"); }
        element.RemoveHandler(routedEvent, throwing);
        value.RoutedEvent = null!;
        Check(value.RoutedEvent is null, "route state restored after exception");
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}
