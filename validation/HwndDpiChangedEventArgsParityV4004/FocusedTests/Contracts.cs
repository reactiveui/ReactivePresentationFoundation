using System.ComponentModel;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "Focused metadata tests retain one cohesive contract inventory.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories are clearer as direct assertions.")]
public sealed class Contracts
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    [Test]
    public void ScaleConstructorPreservesEveryValue()
    {
        var oldDpi = new DpiScale(double.NaN, double.NegativeInfinity);
        var newDpi = new DpiScale(-0.0, double.PositiveInfinity);
        var rectangle = new Rect(-12.5, 8.25, 640.5, 480.75);
        var value = Create(oldDpi, newDpi, rectangle);

        Require(double.IsNaN(value.OldDpi.DpiScaleX), "Old horizontal NaN");
        Require(double.IsNegativeInfinity(value.OldDpi.DpiScaleY), "Old vertical infinity");
        Require(BitConverter.DoubleToInt64Bits(value.NewDpi.DpiScaleX) == BitConverter.DoubleToInt64Bits(-0.0), "Signed zero");
        Require(double.IsPositiveInfinity(value.NewDpi.DpiScaleY), "New vertical infinity");
        Require(value.SuggestedRect == rectangle, "Suggested rectangle");
        Require(!value.Handled, "Handled defaults false");
        value.Handled = true;
        Require(value.Handled && value.SuggestedRect == rectangle, "Handled is independent");
    }

    [Test]
    public void LegacyConstructorConvertsDpiAndNativeRect()
    {
        var pointer = Marshal.AllocHGlobal(4 * sizeof(int));
        try
        {
            Marshal.WriteInt32(pointer, 0, -40);
            Marshal.WriteInt32(pointer, sizeof(int), 20);
            Marshal.WriteInt32(pointer, 2 * sizeof(int), 360);
            Marshal.WriteInt32(pointer, 3 * sizeof(int), 620);
            var value = CreateLegacy(120, 144, 192, 240, pointer);

            Require(value.OldDpi.DpiScaleX == 1.25 && value.OldDpi.DpiScaleY == 1.5, "Old raw DPI conversion");
            Require(value.NewDpi.DpiScaleX == 2.0 && value.NewDpi.DpiScaleY == 2.5, "New raw DPI conversion");
            Require(value.SuggestedRect == new Rect(-40, 20, 400, 600), "Native RECT conversion");
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    [Test]
    public void GetterValuesAreIndependentCopies()
    {
        var value = Create(new DpiScale(1.5, 1.75), new DpiScale(2.25, 2.5), new Rect(1, 2, 3, 4));
        var oldCopy = value.OldDpi;
        var newCopy = value.NewDpi;
        var rectCopy = value.SuggestedRect;
        oldCopy = new DpiScale(7, 8);
        newCopy = new DpiScale(9, 10);
        rectCopy = new Rect(11, 12, 13, 14);

        Require(value.OldDpi.DpiScaleX == 1.5 && oldCopy.DpiScaleX == 7, "Old value copy");
        Require(value.NewDpi.DpiScaleX == 2.25 && newCopy.DpiScaleX == 9, "New value copy");
        Require(value.SuggestedRect.X == 1 && rectCopy.X == 11, "Rectangle value copy");
    }

    [Test]
    public void MetadataMatchesPinnedReferenceAndRuntimeShape()
    {
        var type = typeof(HwndDpiChangedEventArgs);
        Require(type.Assembly.GetName().Name == "PresentationCore", "Physical owner");
        Require(type.FullName == "System.Windows.HwndDpiChangedEventArgs", "Full name");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit), "Type flags");
        Require(type.BaseType == typeof(HandledEventArgs), "Direct base");
        Require(type.GetInterfaces().Length == 0, "No interfaces");
        Require(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length == 0, "No public constructors");

        var constructors = type.GetConstructors(Declared).OrderBy(static item => item.GetParameters().Length).ToArray();
        Require(constructors.Length == 2 && constructors.All(static item => item.IsAssembly), "Two internal constructors");
        VerifyParameters(constructors[0], [typeof(DpiScale), typeof(DpiScale), typeof(Rect)], ["oldDpi", "newDpi", "suggestedRect"]);
        VerifyParameters(constructors[1], [typeof(double), typeof(double), typeof(double), typeof(double), typeof(IntPtr)], ["oldDpiX", "oldDpiY", "newDpiX", "newDpiY", "lParam"]);
        Require(constructors[0].GetCustomAttributesData().Count == 0, "Current constructor attributes");
        Require(constructors[1].GetCustomAttribute<ObsoleteAttribute>() is { Message: null }, "Legacy obsolete marker");

        VerifyProperty(type, nameof(HwndDpiChangedEventArgs.OldDpi), typeof(DpiScale), "_oldDpi");
        VerifyProperty(type, nameof(HwndDpiChangedEventArgs.NewDpi), typeof(DpiScale), "_newDpi");
        VerifyProperty(type, nameof(HwndDpiChangedEventArgs.SuggestedRect), typeof(Rect), "_suggestedRect");
        Require(type.GetProperties(Declared).Length == 3, "Three properties");
        Require(type.GetFields(Declared).Length == 3, "Three backing fields");
        Require(type.GetMethods(Declared).Length == 3, "Three accessors");
        Require(type.GetEvents(Declared).Length == 0, "No events");
        Require(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0, "No nested types");

        var handler = typeof(HwndDpiChangedEventHandler);
        Require(handler.Assembly == type.Assembly && handler.BaseType == typeof(MulticastDelegate), "Delegate identity");
        var invoke = handler.GetMethod("Invoke")!;
        VerifyParameters(invoke, [typeof(object), type], ["sender", "e"]);
        Require(invoke.ReturnType == typeof(void), "Delegate return type");
    }

    [Test]
    public void CandidateIlRetainsCanonicalStorageOrder()
    {
        var type = typeof(HwndDpiChangedEventArgs);
        var constructor = Constructor();
        var calls = CalledMethods(constructor);
        Require(calls.Count == 1, "One base constructor call");
        Require(calls[0].DeclaringType == typeof(HandledEventArgs) && calls[0].Name == ".ctor", "Base constructor first");
        Require(FieldWrites(constructor).Select(static field => field.Name).SequenceEqual(["_oldDpi", "_newDpi", "_suggestedRect"]), "Canonical assignment order");

        foreach (var property in type.GetProperties(Declared))
        {
            Require(property.GetMethod!.GetMethodBody()!.GetILAsByteArray()!.Contains((byte)0x7B), $"{property.Name} getter reads storage");
        }
    }

    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "The explicit call-count assertion documents the delegate contract under test.")]
    public void TypedDelegatePreservesSenderAndArguments()
    {
        var value = Create(new DpiScale(1, 1), new DpiScale(2, 2), new Rect(3, 4, 5, 6));
        var sender = new object();
        var calls = 0;
        HwndDpiChangedEventHandler handler = (actualSender, actualValue) =>
        {
            Require(ReferenceEquals(actualSender, sender) && ReferenceEquals(actualValue, value), "Delegate identity");
            calls++;
        };
        handler(sender, value);
        Require(calls == 1, "One direct callback");
    }

    private static ConstructorInfo Constructor() => typeof(HwndDpiChangedEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(DpiScale), typeof(DpiScale), typeof(Rect)],
        null)!;

    private static ConstructorInfo LegacyConstructor() => typeof(HwndDpiChangedEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(double), typeof(double), typeof(double), typeof(double), typeof(IntPtr)],
        null)!;

    private static HwndDpiChangedEventArgs Create(DpiScale oldDpi, DpiScale newDpi, Rect rect) =>
        (HwndDpiChangedEventArgs)Constructor().Invoke([oldDpi, newDpi, rect]);

    private static HwndDpiChangedEventArgs CreateLegacy(double oldX, double oldY, double newX, double newY, IntPtr pointer) =>
        (HwndDpiChangedEventArgs)LegacyConstructor().Invoke([oldX, oldY, newX, newY, pointer]);

    private static void VerifyProperty(Type type, string name, Type propertyType, string fieldName)
    {
        var property = type.GetProperty(name, Declared)!;
        var getter = property.GetMethod!;
        Require(property.PropertyType == propertyType && getter.IsPublic, $"{name} getter");
        Require(property.GetSetMethod(true) is null, $"{name} has no setter");
        Require(getter.GetCustomAttributesData().Count == 0, $"{name} getter attributes");
        var field = type.GetField(fieldName, Declared)!;
        Require(field.FieldType == propertyType && field.IsPrivate && field.IsInitOnly, $"{name} readonly storage");
        Require(field.GetCustomAttributesData().Count == 0, $"{name} field attributes");
    }

    private static void VerifyParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        Require(parameters.Select(static item => item.ParameterType).SequenceEqual(types), $"{method.Name} parameter types");
        Require(parameters.Select(static item => item.Name).SequenceEqual(names), $"{method.Name} parameter names");
        Require(parameters.All(static item => item.Attributes == ParameterAttributes.None), $"{method.Name} parameter flags");
    }

    private static List<MethodBase> CalledMethods(MethodBase method)
    {
        var bytes = method.GetMethodBody()!.GetILAsByteArray()!;
        var result = new List<MethodBase>();
        for (var index = 0; index < bytes.Length; index++)
        {
            if (bytes[index] is not (0x28 or 0x6F))
            {
                continue;
            }

            result.Add(method.Module.ResolveMethod(BitConverter.ToInt32(bytes, index + 1))!);
            index += sizeof(int);
        }

        return result;
    }

    private static List<FieldInfo> FieldWrites(MethodBase method)
    {
        var bytes = method.GetMethodBody()!.GetILAsByteArray()!;
        var result = new List<FieldInfo>();
        for (var index = 0; index < bytes.Length; index++)
        {
            if (bytes[index] != 0x7D)
            {
                continue;
            }

            result.Add(method.Module.ResolveField(BitConverter.ToInt32(bytes, index + 1))!);
            index += sizeof(int);
        }

        return result;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
