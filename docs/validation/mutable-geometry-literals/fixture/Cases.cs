using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;

namespace NameCompatibilityFixture;

// Original WPF names and calls are deliberately unchanged for portable replay.
public static partial class KnownSignatureGaps
{
    private const int Iterations = 4096;
    private static double _checksum;
    private static object? _boxSink;

    public static int ConverterThicknessDocumentedStrings()
    {
        var converter = new ThicknessConverter();
        var uniform = (Thickness)converter.ConvertFromInvariantString("2")!;
        var pair = (Thickness)converter.ConvertFromInvariantString("2,3")!;
        var four = (Thickness)converter.ConvertFromInvariantString("1,2,3,4")!;
        var units = (Thickness)converter.ConvertFromInvariantString("1in,1cm,1pt,2px")!;
        return Is(uniform, 2, 2, 2, 2) && Is(pair, 2, 3, 2, 3) && Is(four, 1, 2, 3, 4)
            && Near(units.Left, 96) && Near(units.Top, 96 / 2.54) && Near(units.Right, 96 / 72.0) && Near(units.Bottom, 2) ? Success : 0;
    }

    public static int ConverterCornerRadiusDocumentedStrings()
    {
        var converter = new CornerRadiusConverter();
        var uniform = (CornerRadius)converter.ConvertFromInvariantString("2")!;
        var four = (CornerRadius)converter.ConvertFromInvariantString("1,2,3,4")!;
        return Is(uniform, 2, 2, 2, 2) && Is(four, 1, 2, 3, 4) ? Success : 0;
    }

    public static int RealTypeDescriptorConverters()
    {
        var thickness = TypeDescriptor.GetConverter(typeof(Thickness));
        var radius = TypeDescriptor.GetConverter(typeof(CornerRadius));
        return thickness is ThicknessConverter && radius is CornerRadiusConverter
            && Is((Thickness)thickness.ConvertFromInvariantString("1,2,3,4")!, 1, 2, 3, 4)
            && Is((CornerRadius)radius.ConvertFromInvariantString("1,2,3,4")!, 1, 2, 3, 4) ? Success : 0;
    }

    // Observation cases record unknown public-doc details without asserting a guessed WPF result.
    public static int ObserveStringCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        var records = new List<object>();
        try
        {
            foreach (var name in new[] { "", "en-US", "fr-FR", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                records.Add(new { culture = name, thickness = new Thickness(1.25, 2.5, 3.75, 4).ToString(), radius = new CornerRadius(1.25, 2.5, 3.75, 4).ToString() });
            }
        }
        finally { CultureInfo.CurrentCulture = previous; }
        Report(nameof(ObserveStringCulture), records);
        return Success;
    }

    public static int ObserveFloatingPointAndHash()
    {
        var tNaN = new Thickness(double.NaN, 2, 3, 4); var tNaNCopy = tNaN;
        var rNaN = new CornerRadius(double.NaN, 2, 3, 4); var rNaNCopy = rNaN;
        var positiveZero = new Thickness(0); var negativeZero = new Thickness(-0.0);
        Report(nameof(ObserveFloatingPointAndHash), new
        {
            thicknessNaN = new { equalOperator = tNaN == tNaNCopy, equalTyped = tNaN.Equals(tNaNCopy), equalObject = tNaN.Equals((object)tNaNCopy), hash = tNaN.GetHashCode() },
            radiusNaN = new { equalOperator = rNaN == rNaNCopy, equalTyped = rNaN.Equals(rNaNCopy), equalObject = rNaN.Equals((object)rNaNCopy), hash = rNaN.GetHashCode() },
            zeros = new { equal = positiveZero == negativeZero, positiveHash = positiveZero.GetHashCode(), negativeHash = negativeZero.GetHashCode() },
            finiteHashes = new { thickness = new Thickness(1, 2, 3, 4).GetHashCode(), radius = new CornerRadius(1, 2, 3, 4).GetHashCode() },
            negativeRadius = ObserveCreation(static () => new CornerRadius(-1)),
            infiniteRadius = ObserveCreation(static () => new CornerRadius(double.PositiveInfinity)),
            nanRadius = ObserveCreation(static () => new CornerRadius(double.NaN)),
            negativeThickness = ObserveCreation(static () => new Thickness(-1)),
        });
        return Success;
    }

    public static int ObserveConverterCultureAndErrors()
    {
        var records = new List<object>();
        foreach (var converter in new TypeConverter[] { new ThicknessConverter(), new CornerRadiusConverter() })
        {
            foreach (var cultureName in new[] { "", "fr-FR", "de-DE" })
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                object geometry = converter is ThicknessConverter ? new Thickness(1.25, 2.5, 3.75, 4) : new CornerRadius(1.25, 2.5, 3.75, 4);
                records.Add(new { converter = converter.GetType().FullName, culture = cultureName, convertedString = ObserveCreation(() => converter.ConvertTo(null, culture, geometry, typeof(string))) });
            }
            foreach (var source in new object?[] { null, new object(), "", "1,2,3", "1,2,3,4,5", "1,5;2,5;3,5;4,5", 2, 2.5 })
                records.Add(new { converter = converter.GetType().FullName, source = source?.ToString(), sourceType = source?.GetType().FullName, result = ObserveCreation(() => converter.ConvertFrom(null, CultureInfo.GetCultureInfo("fr-FR"), source!)) });
            records.Add(new { converter = converter.GetType().FullName, canConvertString = converter.CanConvertFrom(typeof(string)), canConvertDouble = converter.CanConvertFrom(typeof(double)), canConvertInt = converter.CanConvertFrom(typeof(int)), canConvertObject = converter.CanConvertFrom(typeof(object)), canConvertToString = converter.CanConvertTo(typeof(string)) });
        }
        Report(nameof(ObserveConverterCultureAndErrors), records);
        return Success;
    }

    public static int MeasureLayoutAndConstruction()
    {
        ConstructionCore(64);
        var before = GC.GetAllocatedBytesForCurrentThread();
        ConstructionCore(Iterations);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Report(nameof(MeasureLayoutAndConstruction), new
        {
            iterations = Iterations, constructionAllocatedBytes = bytes, checksum = _checksum,
            thickness = Layout<Thickness>(), radius = Layout<CornerRadius>(),
        });
        return bytes == 0 ? Success : 0;
    }

    public static int MeasureMutableUpdates()
    {
        UpdatesCore(64);
        var before = GC.GetAllocatedBytesForCurrentThread();
        UpdatesCore(Iterations);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Report(nameof(MeasureMutableUpdates), new { iterations = Iterations, allocatedBytes = bytes, checksum = _checksum });
        return bytes == 0 ? Success : 0;
    }

    public static int MeasureBoxingPositiveControl()
    {
        BoxingCore(64);
        var before = GC.GetAllocatedBytesForCurrentThread();
        BoxingCore(Iterations);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Report(nameof(MeasureBoxingPositiveControl), new { iterations = Iterations, allocatedBytes = bytes, finalBoxType = _boxSink?.GetType().FullName });
        return bytes > 0 ? Success : 0;
    }

    public static int AuditPinnedReference()
    {
        var path = Environment.GetEnvironmentVariable("RPF_GEOMETRY_REFERENCE_PATH") ?? throw new InvalidOperationException("Set the pinned reference path.");
        Report(nameof(AuditPinnedReference), GeometryPublicMetadata.Read(path));
        return Success;
    }

    private static bool Near(double actual, double expected) => Math.Abs(actual - expected) <= 1e-12;
    private static object Layout<T>() where T : struct => new { managedBytes = Unsafe.SizeOf<T>(), marshalledBytes = Marshal.SizeOf<T>(), references = RuntimeHelpers.IsReferenceOrContainsReferences<T>(), kind = typeof(T).StructLayoutAttribute!.Value.ToString(), pack = typeof(T).StructLayoutAttribute!.Pack, explicitSize = typeof(T).StructLayoutAttribute!.Size };
    private static object ObserveCreation(Func<object?> create)
    {
        try { var value = create(); return new { success = true, type = value?.GetType().FullName, text = value?.ToString() }; }
        catch (Exception error) { return new { success = false, exceptionType = error.GetType().FullName, error.Message }; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ConstructionCore(int count)
    {
        double sum = 0;
        for (var i = 0; i < count; i++) { var t = new Thickness(i, i + 1, i + 2, i + 3); var r = new CornerRadius(i, i + 1, i + 2, i + 3); sum += t.Left + t.Bottom + r.TopRight + r.BottomRight; }
        _checksum = sum;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void UpdatesCore(int count)
    {
        Thickness t = default; CornerRadius r = default; double sum = 0;
        for (var i = 0; i < count; i++) { t.Left = i; t.Top = i + 1; t.Right = i + 2; t.Bottom = i + 3; r.TopLeft = i; r.TopRight = i + 1; r.BottomRight = i + 2; r.BottomLeft = i + 3; sum += t.Left + t.Bottom + r.TopRight + r.BottomRight; }
        _checksum = sum;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void BoxingCore(int count)
    {
        for (var i = 0; i < count; i++) { _boxSink = new Thickness(i); _boxSink = new CornerRadius(i); }
    }
    private static void Report(string name, object value)
    {
        var directory = Environment.GetEnvironmentVariable("RPF_GEOMETRY_REPORT_DIRECTORY") ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, name + ".json"), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals }));
    }
}
