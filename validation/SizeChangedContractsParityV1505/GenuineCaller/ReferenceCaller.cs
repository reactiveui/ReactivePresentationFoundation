using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

public static class SizeChangedContractsReferenceCaller
{
    private static readonly ConstructorInfo Constructor = typeof(SizeChangedEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(UIElement), typeof(SizeChangedInfo) }, null)!;
    private static readonly MethodInfo Update = typeof(SizeChangedInfo).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly MethodInfo Dispatch = typeof(SizeChangedEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static SizeChangedEventArgs New(UIElement? element, SizeChangedInfo? info)
    {
        try { return (SizeChangedEventArgs)Constructor.Invoke(new object?[] { element, info }); }
        catch (TargetInvocationException error) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException!).Throw(); throw; }
    }
    public static void Verify() { Metadata(); Payloads(); Copies(); DelegateIdentity(); DelegateMulticast(); }
    public static void Metadata()
    {
        Check(typeof(SizeChangedInfo).Assembly.GetName().Name == "PresentationCore", "info physical owner");
        Check(typeof(SizeChangedEventArgs).Assembly.GetName().Name == "PresentationFramework", "args physical owner");
        Check(typeof(SizeChangedEventHandler).Assembly == typeof(SizeChangedEventArgs).Assembly, "delegate physical owner");
        Check(Constructor.IsAssembly && typeof(SizeChangedEventArgs).GetConstructors().Length == 0, "internal constructor");
        Check(Constructor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "element", "info" }), "constructor names");
        Check(typeof(SizeChangedEventArgs).BaseType == typeof(RoutedEventArgs), "routed base");
        Check(Dispatch.IsFamily && Dispatch.IsVirtual && !Dispatch.IsFinal, "protected override");
        var nullable = new NullabilityInfoContext();
        foreach (var type in new[] { typeof(SizeChangedInfo), typeof(SizeChangedEventArgs) })
        {
            Check(!type.IsSealed, "unsealed contract");
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Check(property.SetMethod is null, "readonly property");
                Check(!property.GetMethod!.IsDefined(typeof(CompilerGeneratedAttribute)), "explicit getter");
            }
        }
        Check(nullable.Create(typeof(SizeChangedInfo).GetConstructors()[0].GetParameters()[0]).ReadState == NullabilityState.Unknown, "oblivious element");
        foreach (var parameter in typeof(SizeChangedEventHandler).GetMethod("Invoke")!.GetParameters())
            Check(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "oblivious delegate");
        Check(typeof(SizeChangedInfo).GetField("Next", BindingFlags.Instance | BindingFlags.NonPublic)!.IsAssembly, "internal next");
    }
    public static void Payloads()
    {
        var element = new UIElement();
        foreach (var previous in new[] { default(Size), new Size(3, 4), Size.Empty, new Size(double.NaN, double.PositiveInfinity) })
        foreach (var width in new[] { false, true })
        foreach (var height in new[] { false, true })
        {
            var info = new SizeChangedInfo(element, previous, width, height);
            var args = New(element, info);
            Check(info.PreviousSize.Equals(previous) && args.PreviousSize.Equals(previous), "previous snapshot");
            Check(info.WidthChanged == width && args.WidthChanged == width, "width flag");
            Check(info.HeightChanged == height && args.HeightChanged == height, "height flag");
            Check(info.NewSize.Equals(element.RenderSize) && args.NewSize.Equals(element.RenderSize), "current rendered size");
            Check(args.RoutedEvent is null && args.Source is null && !args.Handled, "initial routed state");
            var stored = typeof(SizeChangedInfo).GetProperty("Element", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(info);
            Check(ReferenceEquals(stored, element), "element identity");
            Update.Invoke(info, new object[] { false, false });
            Check(info.WidthChanged == width && info.HeightChanged == height, "false preserves flags");
            Update.Invoke(info, new object[] { true, true });
            Check(info.WidthChanged && info.HeightChanged, "flags accumulate");
            Check(args.WidthChanged == width && args.HeightChanged == height, "args flags are snapshot");
        }
        var nullInfo = new SizeChangedInfo(null!, Size.Empty, false, true);
        Check(nullInfo.PreviousSize.IsEmpty && nullInfo.HeightChanged, "null element accepted");
        Expect<NullReferenceException>(() => _ = nullInfo.NewSize);
        ExpectNull("info", () => New(null, null));
        ExpectNull("info", () => New(element, null));
        ExpectNull("element", () => New(null, nullInfo));
    }
    public static void Copies()
    {
        var first = new UIElement(); var second = new UIElement();
        var info = new SizeChangedInfo(first, new Size(7, 8), true, false);
        var args = New(second, info);
        first.Arrange(new Rect(0, 0, 21, 22));
        second.Arrange(new Rect(0, 0, 31, 32));
        Check(info.NewSize.Equals(first.RenderSize) && args.NewSize.Equals(second.RenderSize), "independent live elements");
        second.Arrange(new Rect(0, 0, 41, 42));
        Check(args.NewSize.Equals(second.RenderSize) && args.PreviousSize.Equals(new Size(7, 8)), "live new size and fixed previous");
        var next = typeof(SizeChangedInfo).GetField("Next", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Check(next.GetValue(info) is null, "initial next"); next.SetValue(info, info);
        Check(ReferenceEquals(next.GetValue(info), info), "mutable next");
    }
    public static void DelegateIdentity()
    {
        var value = New(new UIElement(), new SizeChangedInfo(null!, default, false, false));
        var dispatch = Dispatch.CreateDelegate<Action<SizeChangedEventArgs, Delegate, object?>>();
        var target = new object();
        dispatch(value, new SizeChangedEventHandler((sender, e) => Check(ReferenceEquals(sender, target) && ReferenceEquals(e, value), "typed identities")), target);
        dispatch(value, new SizeChangedEventHandler((sender, _) => Check(sender is null, "null sender")), null);
        Expect<NullReferenceException>(() => dispatch(value, null!, target));
        Expect<InvalidCastException>(() => dispatch(value, new RoutedEventHandler((_, _) => { }), target));
        Expect<InvalidCastException>(() => dispatch(value, new EventHandler<SizeChangedEventArgs>((_, _) => { }), target));
    }
    public static void DelegateMulticast()
    {
        var element = new UIElement();
        var value = New(element, new SizeChangedInfo(element, default, true, true));
        var dispatch = Dispatch.CreateDelegate<Action<SizeChangedEventArgs, Delegate, object?>>();
        var calls = 0;
        SizeChangedEventHandler first = (_, e) => { calls++; e.Handled = true; };
        SizeChangedEventHandler second = (_, e) => { Check(calls == 1 && e.Handled, "ordered multicast"); calls++; };
        dispatch(value, first + second, element); Check(calls == 2, "multicast count");
        var failure = new ApplicationException("sentinel");
        SizeChangedEventHandler throwing = (_, _) => throw failure;
        try { dispatch(value, throwing + second, element); throw new InvalidOperationException("missing failure"); }
        catch (ApplicationException error) { Check(ReferenceEquals(error, failure), "unwrapped exception"); }
        var routed = EventManager.RegisterRoutedEvent("SizeV1505" + Guid.NewGuid().ToString("N"), RoutingStrategy.Direct,
            typeof(SizeChangedEventHandler), typeof(SizeChangedContractsReferenceCaller));
        value.RoutedEvent = routed; value.Handled = false; calls = 0;
        element.AddHandler(routed, first); element.RaiseEvent(value); Check(calls == 1, "typed routed dispatch");
        element.RemoveHandler(routed, first); value.Handled = false; element.RaiseEvent(value); Check(calls == 1, "route cleanup");
    }
    private static void ExpectNull(string name, Action action)
    {
        try { action(); } catch (ArgumentNullException error) { Check(error.ParamName == name, "null validation order"); return; }
        throw new InvalidOperationException("Expected null failure");
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}
