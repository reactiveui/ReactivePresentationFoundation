using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

public static class DpiChangedEventArgsReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Payload();
        NullBaseState();
        TypedDelegate();
    }

    public static void Shape()
    {
        var type = typeof(DpiChangedEventArgs);
        Require(type.IsPublic && type.IsSealed && type.BaseType == typeof(RoutedEventArgs), "Sealed routed event data");
        Require(type.Assembly.GetName().Name == "PresentationCore", "Physical PresentationCore owner");
        Require(type.GetConstructors().Length == 0, "No public constructor");
        var ctor = Constructor();
        Require(ctor.IsAssembly, "Internal canonical constructor");
        Require(type.GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is null, "Inherits base invocation");
        foreach (var name in new[] { "OldDpi", "NewDpi" })
        {
            var property = type.GetProperty(name)!;
            Require(property.PropertyType == typeof(DpiScale) && property.GetMethod!.IsPublic, "Public DpiScale getter");
            // The 10.0.13 reference assembly exposes explicit getters, while the retained
            // canonical runtime source uses auto-properties with private setters. Match
            // the reference public metadata; private implementation identity is not a contract.
            Require(!property.GetMethod.IsDefined(typeof(CompilerGeneratedAttribute), false), "Reference getter has no compiler-generated attribute");
            Require(property.GetSetMethod() is null, "No public setter");
            var nullability = new NullabilityInfoContext().Create(property);
            Require(nullability.ReadState == NullabilityState.NotNull && nullability.WriteState == NullabilityState.Unknown, "Reference property nullability");
        }
    }

    public static void Payload()
    {
        var oldDpi = new DpiScale(1.25, 1.5);
        var newDpi = new DpiScale(2, 2.5);
        var source = new object();
        var routedEvent = EventManager.RegisterRoutedEvent("DpiPayloadV1483", RoutingStrategy.Direct, typeof(DpiChangedEventHandler), typeof(DpiChangedEventArgsReferenceCaller));
        var e = Create(oldDpi, newDpi, routedEvent, source);
        oldDpi = new DpiScale(9, 10);
        newDpi = new DpiScale(11, 12);
        Require(e.OldDpi.DpiScaleX == 1.25 && e.OldDpi.DpiScaleY == 1.5, "Old scale copied by value");
        Require(e.NewDpi.DpiScaleX == 2 && e.NewDpi.DpiScaleY == 2.5, "New scale copied by value");
        var copy = e.OldDpi;
        copy = new DpiScale(7, 8);
        Require(e.OldDpi.DpiScaleX == 1.25 && copy.DpiScaleX == 7, "Getter returns value copy");
        Require(ReferenceEquals(e.RoutedEvent, routedEvent) && ReferenceEquals(e.Source, source) && ReferenceEquals(e.OriginalSource, source), "Base constructor receives event and source");
        Require(!e.Handled, "Initially unhandled");
        e.Handled = true;
        Require(e.Handled, "Inherited handled state");
    }

    public static void NullBaseState()
    {
        var e = Create(default, default, null!, null!);
        Require(e.RoutedEvent is null && e.Source is null && e.OriginalSource is null, "Null base inputs retained");
        Require(e.OldDpi.DpiScaleX == 0 && e.NewDpi.DpiScaleY == 0, "Default scale payload retained");
    }

    public static void TypedDelegate()
    {
        var e = Create(new DpiScale(double.NaN, double.PositiveInfinity), new DpiScale(-1, 0), null!, null!);
        var sender = new object();
        var calls = 0;
        DpiChangedEventHandler handler = (actualSender, actualArgs) =>
        {
            Require(ReferenceEquals(actualSender, sender) && ReferenceEquals(actualArgs, e), "Typed delegate receives original objects");
            Require(double.IsNaN(actualArgs.OldDpi.DpiScaleX) && double.IsPositiveInfinity(actualArgs.OldDpi.DpiScaleY), "Special scale payload retained");
            Require(actualArgs.NewDpi.DpiScaleX == -1 && actualArgs.NewDpi.DpiScaleY == 0, "Unvalidated scale payload retained");
            calls++;
        };
        handler(sender, e);
        Require(calls == 1, "Direct typed delegate invocation");
    }

    private static ConstructorInfo Constructor() => typeof(DpiChangedEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(DpiScale), typeof(DpiScale), typeof(RoutedEvent), typeof(object) }, null)!;
    private static DpiChangedEventArgs Create(DpiScale oldDpi, DpiScale newDpi, RoutedEvent routedEvent, object source) => (DpiChangedEventArgs)Constructor().Invoke(new object?[] { oldDpi, newDpi, routedEvent, source });
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
