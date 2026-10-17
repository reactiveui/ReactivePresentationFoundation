using System.Globalization;
using System.Reflection;
using System.Windows;

public static class DpiScaleReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Defaults();
        RawValues();
        Copies();
        Cultures();
        Equality();
    }

    public static void Shape()
    {
        var type = typeof(DpiScale);
        Require(type.Assembly.GetName().Name == "PresentationCore", "Physical PresentationCore owner");
        Require(type.IsPublic && type.IsValueType && type.IsSealed && type.IsLayoutSequential, "Canonical struct flags");
        Require(type.GetInterfaces().Length == 0, "No declared equality or formatting interfaces");
        Require(!type.CustomAttributes.Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"), "Struct is not readonly");
        var ctor = type.GetConstructor(new[] { typeof(double), typeof(double) })!;
        Require(ctor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "dpiScaleX", "dpiScaleY" }), "Constructor parameter names");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(properties.Length == 5, "Exactly five properties");
        foreach (var property in properties)
        {
            Require(property.PropertyType == typeof(double) && property.GetMethod!.IsPublic && property.SetMethod is null, "Get-only double property");
            Require(!property.GetMethod.CustomAttributes.Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"), "Canonical non-readonly getter metadata");
        }
        Require(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 5, "No extra public equality or operators");
    }

    public static void Defaults() => Check(default, 0, 0);

    public static void RawValues()
    {
        double[] values = [0, -0.0, 1, 1.25, 1.5, 2, -1, -2.75, double.Epsilon, -double.Epsilon,
            double.MaxValue, double.MinValue, double.PositiveInfinity, double.NegativeInfinity,
            BitConverter.Int64BitsToDouble(0x7ff8000000000042), BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000023)),
            BitConverter.Int64BitsToDouble(1), BitConverter.Int64BitsToDouble(0x0010000000000000), 1.0 / 96, 3.141592653589793];
        foreach (var x in values)
            foreach (var y in values)
                Check(new DpiScale(x, y), x, y);
    }

    public static void Copies()
    {
        var original = new DpiScale(1.25, 2.5);
        var copy = original;
        object boxed = original;
        var array = new[] { original };
        original = new DpiScale(-3, -4);
        Check(copy, 1.25, 2.5);
        Check((DpiScale)boxed, 1.25, 2.5);
        Check(array[0], 1.25, 2.5);
        Check(original, -3, -4);
    }

    public static void Cultures()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            foreach (var name in new[] { "en-US", "fr-FR", "ar-SA", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                Check(new DpiScale(1.25, -2.5), 1.25, -2.5);
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    public static void Equality()
    {
        var method = typeof(DpiScale).GetMethod("Equals", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(DpiScale) }, null)!;
        Require(method is not null && method.IsAssembly, "Canonical internal equality helper");
        foreach (var pair in new[] {
            (new DpiScale(1, 2), new DpiScale(1, 2), true),
            (new DpiScale(1, 2), new DpiScale(3, 2), false),
            (new DpiScale(1, 2), new DpiScale(1, 3), false),
            (new DpiScale(0, -0.0), new DpiScale(-0.0, 0), true),
            (new DpiScale(double.NaN, 2), new DpiScale(double.NaN, 2), false),
            (new DpiScale(1, double.NaN), new DpiScale(1, double.NaN), false) })
            Require((bool)method!.Invoke(pair.Item1, new object[] { pair.Item2 })! == pair.Item3, "Internal component equality");
    }

    private static void Check(DpiScale value, double x, double y)
    {
        Bits(value.DpiScaleX, x, "X retains raw bits");
        Bits(value.DpiScaleY, y, "Y retains raw bits");
        Bits(value.PixelsPerDip, y, "PixelsPerDip is Y");
        Bits(value.PixelsPerInchX, 96.0 * x, "X PPI scales by 96");
        Bits(value.PixelsPerInchY, 96.0 * y, "Y PPI scales by 96");
    }

    private static void Bits(double actual, double expected, string message) =>
        Require(BitConverter.DoubleToInt64Bits(actual) == BitConverter.DoubleToInt64Bits(expected), message);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
