using System.Reflection;
using System.Windows;
using System.Windows.Data;

public static class DataTransferReferenceCaller
{
    private static readonly DependencyProperty Property = DependencyProperty.RegisterAttached("DataTransferParityV1435", typeof(object), typeof(DataTransferReferenceCaller));
    private static readonly ConstructorInfo Constructor = typeof(DataTransferEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(DependencyObject), typeof(DependencyProperty) }, null)!;
    private static readonly MethodInfo DispatchMethod = typeof(DataTransferEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static DataTransferEventArgs New(DependencyObject? target, DependencyProperty? property) => (DataTransferEventArgs)Constructor.Invoke(new object?[] { target, property });
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); Route(); }
    public static void Construction()
    {
        Check(!typeof(DataTransferEventArgs).IsSealed && typeof(DataTransferEventArgs).BaseType == typeof(RoutedEventArgs), "nonsealed routed args");
        Check(Constructor.IsAssembly && typeof(DataTransferEventArgs).GetConstructors().Length == 0, "internal-only constructor");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && !DispatchMethod.IsFinal && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override slot");
        foreach (var propertyName in new[] { "TargetObject", "Property" })
            Check(typeof(DataTransferEventArgs).GetProperty(propertyName)!.SetMethod is null, "read-only getter " + propertyName);
        foreach (var target in new DependencyObject?[] { null, new DependencyObject() })
        foreach (var property in new DependencyProperty?[] { null, Property })
        {
            var value = New(target, property);
            Check(ReferenceEquals(value.TargetObject, target) && ReferenceEquals(value.Property, property), "constructor preserves nulls/identities");
            Check(value.RoutedEvent is null && value.Source is null && value.OriginalSource is null && !value.Handled, "default routed state");
            value.Source = new object(); value.Handled = true;
            Check(ReferenceEquals(value.TargetObject, target) && ReferenceEquals(value.Property, property), "immutable binding target independent of routed state");
        }
    }
    public static void Dispatch()
    {
        var value = New(new DependencyObject(), Property);
        var dispatch = DispatchMethod.CreateDelegate<Action<Delegate, object?>>(value);
        var target = new object(); var calls = 0;
        EventHandler<DataTransferEventArgs> first = (sender, e) => { Check(ReferenceEquals(sender, target) && ReferenceEquals(e, value), "actual target/args identities"); calls++; e.Handled = true; };
        EventHandler<DataTransferEventArgs> second = (_, e) => { Check(calls == 1 && e.Handled, "multicast order and state"); calls++; };
        dispatch(first + second, target); Check(calls == 2, "multicast count");
        dispatch(new EventHandler<DataTransferEventArgs>((sender, e) => Check(sender is null && ReferenceEquals(e, value), "null sender preserved")), null);
        Expect<NullReferenceException>(() => dispatch(null!, target));
        Expect<InvalidCastException>(() => dispatch(new RoutedEventHandler((_, _) => { }), target));
        // A distinct delegate type remains incompatible even when EventHandler<T> supports contravariance.
        Expect<InvalidCastException>(() => dispatch(new Action<object, DataTransferEventArgs>((_, _) => { }), null));
        var failure = new ApplicationException("handler failure");
        EventHandler<DataTransferEventArgs> throwing = (_, _) => throw failure;
        EventHandler<DataTransferEventArgs> unreachable = (_, _) => throw new InvalidOperationException("multicast continued after failure");
        try { dispatch(throwing + unreachable, target); throw new InvalidOperationException("expected handler failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "handler error identity unwrapped"); }
    }
    public static void Route()
    {
        var element = new UIElement(); var bindingTarget = new DependencyObject();
        var routedEvent = EventManager.RegisterRoutedEvent("DataTransferV1435" + Guid.NewGuid().ToString("N"), RoutingStrategy.Direct, typeof(EventHandler<DataTransferEventArgs>), typeof(DataTransferReferenceCaller));
        var value = New(bindingTarget, Property); value.RoutedEvent = routedEvent;
        var calls = 0;
        EventHandler<DataTransferEventArgs> handler = (sender, e) => { Check(ReferenceEquals(sender, element) && ReferenceEquals(e, value) && ReferenceEquals(e.TargetObject, bindingTarget), "route dispatch identities"); calls++; };
        element.AddHandler(routedEvent, handler);
        element.RaiseEvent(value);
        Check(calls == 1, "route invokes typed override");
        element.RemoveHandler(routedEvent, handler);
        var failure = new ApplicationException("routed handler failure");
        EventHandler<DataTransferEventArgs> throwing = (_, _) => throw failure;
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
