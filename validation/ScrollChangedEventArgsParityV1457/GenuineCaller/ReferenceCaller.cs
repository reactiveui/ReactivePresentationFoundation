using System.Reflection;
using System.Windows;
using System.Windows.Controls;

public static class ScrollChangedReferenceCaller
{
    private static readonly Type[] Signature = { typeof(Vector), typeof(Vector), typeof(Size), typeof(Vector), typeof(Size), typeof(Vector) };
    private static readonly ConstructorInfo Constructor = typeof(ScrollChangedEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Signature, null)!;
    private static readonly MethodInfo DispatchMethod = typeof(ScrollChangedEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static ScrollChangedEventArgs New(Vector offset, Vector offsetChange, Size extent, Vector extentChange, Size viewport, Vector viewportChange) => (ScrollChangedEventArgs)Constructor.Invoke(new object[] { offset, offsetChange, extent, extentChange, viewport, viewportChange });
    private static ScrollChangedEventArgs Distinct() => New(new Vector(1, 2), new Vector(-3, -4), new Size(5, 6), new Vector(-7, 8), new Size(9, 10), new Vector(11, -12));
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); Route(); }
    private static double[] Components(ScrollChangedEventArgs e) => new[] { e.HorizontalOffset, e.VerticalOffset, e.HorizontalChange, e.VerticalChange, e.ExtentWidth, e.ExtentHeight, e.ExtentWidthChange, e.ExtentHeightChange, e.ViewportWidth, e.ViewportHeight, e.ViewportWidthChange, e.ViewportHeightChange };
    private static void Equal(double[] actual, double[] expected)
    {
        Check(actual.Length == expected.Length, "component count");
        for (var i = 0; i < actual.Length; i++) Check(BitConverter.DoubleToInt64Bits(actual[i]) == BitConverter.DoubleToInt64Bits(expected[i]), "component bits " + i);
    }
    public static void Construction()
    {
        Check(!typeof(ScrollChangedEventArgs).IsSealed && typeof(ScrollChangedEventArgs).BaseType == typeof(RoutedEventArgs), "nonsealed routed args");
        Check(Constructor.IsAssembly && typeof(ScrollChangedEventArgs).GetConstructors().Length == 0, "internal-only constructor");
        Check(Constructor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "offset", "offsetChange", "extent", "extentChange", "viewport", "viewportChange" }), "canonical constructor names");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && !DispatchMethod.IsFinal && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override slot");
        Check(DispatchMethod.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "genericHandler", "genericTarget" }), "override names");
        var invoke = typeof(ScrollChangedEventHandler).GetMethod("Invoke")!;
        Check(typeof(ScrollChangedEventHandler).IsSealed && typeof(ScrollChangedEventHandler).BaseType == typeof(MulticastDelegate) && invoke.ReturnType == typeof(void), "canonical delegate");
        Check(invoke.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(object), typeof(ScrollChangedEventArgs) }) && invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "delegate parameters");
        var properties = typeof(ScrollChangedEventArgs).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        Check(properties.Length == 12 && properties.All(p => p.PropertyType == typeof(double) && p.GetMethod!.IsPublic && p.SetMethod is null), "twelve read-only double getters");
        var value = Distinct();
        var expected = new double[] { 1, 2, -3, -4, 5, 6, -7, 8, 9, 10, 11, -12 };
        Equal(Components(value), expected);
        var inputOffset = new Vector(1, 2); var inputExtent = new Size(5, 6);
        var snapshot = New(inputOffset, new Vector(-3, -4), inputExtent, new Vector(-7, 8), new Size(9, 10), new Vector(11, -12));
        inputOffset.X = 100; inputExtent.Width = 200;
        Equal(Components(snapshot), expected);
        Check(value.RoutedEvent is null && value.Source is null && value.OriginalSource is null && !value.Handled, "default routed state");
        value.Source = new object(); value.Handled = true;
        Equal(Components(value), expected);
        Equal(Components(New(default, default, default, default, default, default)), new double[12]);
        var empty = New(new Vector(double.NaN, double.PositiveInfinity), new Vector(double.NegativeInfinity, -0.0), Size.Empty, new Vector(double.MaxValue, double.MinValue), Size.Empty, new Vector(double.Epsilon, -double.Epsilon));
        Equal(Components(empty), new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -0.0, double.NegativeInfinity, double.NegativeInfinity, double.MaxValue, double.MinValue, double.NegativeInfinity, double.NegativeInfinity, double.Epsilon, -double.Epsilon });
    }
    public static void Dispatch()
    {
        var value = Distinct();
        var dispatch = DispatchMethod.CreateDelegate<Action<Delegate, object?>>(value);
        var target = new object(); var calls = 0;
        ScrollChangedEventHandler first = (sender, e) => { Check(ReferenceEquals(sender, target) && ReferenceEquals(e, value), "actual target/args identities"); calls++; e.Handled = true; };
        ScrollChangedEventHandler second = (_, e) => { Check(calls == 1 && e.Handled, "multicast order and state"); calls++; };
        dispatch(first + second, target); Check(calls == 2, "multicast count");
        dispatch(new ScrollChangedEventHandler((sender, e) => Check(sender is null && ReferenceEquals(e, value), "null sender preserved")), null);
        Expect<NullReferenceException>(() => dispatch(null!, target));
        Expect<InvalidCastException>(() => dispatch(new RoutedEventHandler((_, _) => { }), target));
        Expect<InvalidCastException>(() => dispatch(new EventHandler<ScrollChangedEventArgs>((_, _) => { }), null));
        var failure = new ApplicationException("handler failure");
        ScrollChangedEventHandler throwing = (_, _) => throw failure;
        ScrollChangedEventHandler unreachable = (_, _) => throw new InvalidOperationException("multicast continued after failure");
        try { dispatch(throwing + unreachable, target); throw new InvalidOperationException("expected handler failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "handler error identity unwrapped"); }
    }
    public static void Route()
    {
        var element = new UIElement();
        var routedEvent = EventManager.RegisterRoutedEvent("ScrollChangedV1457" + Guid.NewGuid().ToString("N"), RoutingStrategy.Direct, typeof(ScrollChangedEventHandler), typeof(ScrollChangedReferenceCaller));
        var value = Distinct(); value.RoutedEvent = routedEvent;
        var calls = 0;
        ScrollChangedEventHandler handler = (sender, e) => { Check(ReferenceEquals(sender, element) && ReferenceEquals(e, value) && e.ExtentWidth == 5 && e.ViewportWidth == 9, "route dispatch identities/state"); calls++; };
        element.AddHandler(routedEvent, handler);
        element.RaiseEvent(value);
        Check(calls == 1, "route invokes typed override");
        element.RemoveHandler(routedEvent, handler);
        var failure = new ApplicationException("routed handler failure");
        ScrollChangedEventHandler throwing = (_, _) => throw failure;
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
