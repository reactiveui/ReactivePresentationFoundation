using System.Reflection;
using System.Windows.Media.TextFormatting;

public static class TextEmbeddedObjectMetricsOfficialCallerV2362
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        TextEmbeddedObjectMetrics finite = new(width: 12.5, height: 8.25, baseline: 3.75);
        Check(finite.Width == 12.5, "named width getter"); // 1
        Check(finite.Height == 8.25, "named height getter"); // 2
        Check(finite.Baseline == 3.75, "named baseline getter"); // 3
        TextEmbeddedObjectMetrics negative = new(width: -12.5, height: -8.25, baseline: -3.75);
        Check(negative.Width == -12.5 && negative.Height == -8.25 && negative.Baseline == -3.75, "negative dimensions and baseline accepted unchanged"); // 4
        TextEmbeddedObjectMetrics? absent = default;
        Check(absent is null, "default class reference is null"); // 5
        TextEmbeddedObjectMetrics zero = new(width: 0d, height: 0d, baseline: 0d);
        Check(Bits(zero.Width) == 0 && Bits(zero.Height) == 0 && Bits(zero.Baseline) == 0, "positive zero in all getters"); // 6
        double minusZero = BitConverter.Int64BitsToDouble(long.MinValue);
        TextEmbeddedObjectMetrics negativeZero = new(width: minusZero, height: minusZero, baseline: minusZero);
        Check(Bits(negativeZero.Width) == long.MinValue && Bits(negativeZero.Height) == long.MinValue && Bits(negativeZero.Baseline) == long.MinValue, "negative zero in all getters"); // 7
        TextEmbeddedObjectMetrics mixedZero = new(width: minusZero, height: 0d, baseline: minusZero);
        Check(Bits(mixedZero.Width) == long.MinValue && Bits(mixedZero.Height) == 0 && Bits(mixedZero.Baseline) == long.MinValue, "zero signs remain independent"); // 8
        TextEmbeddedObjectMetrics infinity = new(width: double.PositiveInfinity, height: double.NegativeInfinity, baseline: double.PositiveInfinity);
        Check(Bits(infinity.Width) == 0x7ff0000000000000L && Bits(infinity.Height) == unchecked((long)0xfff0000000000000UL) && Bits(infinity.Baseline) == 0x7ff0000000000000L, "mixed signed infinities accepted"); // 9
        TextEmbeddedObjectMetrics reverseInfinity = new(width: double.NegativeInfinity, height: double.PositiveInfinity, baseline: double.NegativeInfinity);
        Check(Bits(reverseInfinity.Width) == unchecked((long)0xfff0000000000000UL) && Bits(reverseInfinity.Height) == 0x7ff0000000000000L && Bits(reverseInfinity.Baseline) == unchecked((long)0xfff0000000000000UL), "opposite signed infinities accepted"); // 10
        TextEmbeddedObjectMetrics nan = new(width: BitConverter.Int64BitsToDouble(0x7ff8000000000042L), height: BitConverter.Int64BitsToDouble(0x7ff8000000000023L), baseline: BitConverter.Int64BitsToDouble(0x7ff8000000000017L));
        Check(double.IsNaN(nan.Width) && double.IsNaN(nan.Height) && double.IsNaN(nan.Baseline), "NaN accepted in all positions"); // 11
        Check(Bits(nan.Width) == 0x7ff8000000000042L, "width quiet NaN payload preserved"); // 12
        Check(Bits(nan.Height) == 0x7ff8000000000023L, "height quiet NaN payload preserved"); // 13
        Check(Bits(nan.Baseline) == 0x7ff8000000000017L, "baseline quiet NaN payload preserved"); // 14
        double signedNan = BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000069UL));
        TextEmbeddedObjectMetrics negativeNan = new(width: signedNan, height: signedNan, baseline: signedNan);
        Check(Bits(negativeNan.Width) == unchecked((long)0xfff8000000000069UL) && Bits(negativeNan.Height) == unchecked((long)0xfff8000000000069UL) && Bits(negativeNan.Baseline) == unchecked((long)0xfff8000000000069UL), "negative quiet NaN sign and payload preserved"); // 15
        TextEmbeddedObjectMetrics tiny = new(width: double.Epsilon, height: double.Epsilon, baseline: double.Epsilon);
        Check(Bits(tiny.Width) == 1 && Bits(tiny.Height) == 1 && Bits(tiny.Baseline) == 1, "positive subnormal all positions"); // 16
        TextEmbeddedObjectMetrics negativeTiny = new(width: -double.Epsilon, height: -double.Epsilon, baseline: -double.Epsilon);
        Check(Bits(negativeTiny.Width) == unchecked((long)0x8000000000000001UL) && Bits(negativeTiny.Height) == unchecked((long)0x8000000000000001UL) && Bits(negativeTiny.Baseline) == unchecked((long)0x8000000000000001UL), "negative subnormal all positions"); // 17
        TextEmbeddedObjectMetrics extremes = new(width: double.MaxValue, height: double.MinValue, baseline: double.MaxValue);
        Check(Bits(extremes.Width) == 0x7fefffffffffffffL && Bits(extremes.Height) == unchecked((long)0xffefffffffffffffUL) && Bits(extremes.Baseline) == 0x7fefffffffffffffL, "finite extremes preserved"); // 18
        TextEmbeddedObjectMetrics outsideHeight = new(width: 2, height: 1, baseline: 1000);
        Check(outsideHeight.Width == 2 && outsideHeight.Height == 1 && outsideHeight.Baseline == 1000, "baseline outside height is not clamped"); // 19
        TextEmbeddedObjectMetrics alias = finite;
        Check(ReferenceEquals(finite, alias), "assignment preserves reference identity"); // 20
        Check(finite.Equals(alias) && ((object)finite).Equals(alias), "inherited equality accepts same reference"); // 21
        TextEmbeddedObjectMetrics distinct = new(width: 12.5, height: 8.25, baseline: 3.75);
        Check(!ReferenceEquals(finite, distinct), "same constructor values yield distinct references"); // 22
        Check(!finite.Equals(distinct) && !object.Equals(finite, distinct), "inherited equality does not compare metric values"); // 23
        Check(!finite.Equals(null) && !finite.Equals(new object()), "inherited equality rejects null and other object"); // 24
        DerivedMetrics derived = new(width: -7.5, height: 4.25, baseline: 19);
        Check(derived.Width == -7.5 && derived.Height == 4.25 && derived.Baseline == 19, "nonsealed class derived constructor pass-through"); // 25
        DerivedMetrics derivedBits = new(width: signedNan, height: minusZero, baseline: double.NegativeInfinity);
        Check(Bits(derivedBits.Width) == unchecked((long)0xfff8000000000069UL) && Bits(derivedBits.Height) == long.MinValue && Bits(derivedBits.Baseline) == unchecked((long)0xfff0000000000000UL), "derived pass-through retains exceptional bits"); // 26
        TextEmbeddedObjectMetrics baseReference = derived;
        Check(ReferenceEquals(baseReference, derived) && baseReference.Width == -7.5 && baseReference.Height == 4.25 && baseReference.Baseline == 19, "derived base reference and getters"); // 27

        Type type = typeof(TextEmbeddedObjectMetrics);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.IsPublic && type.IsClass && !type.IsValueType && !type.IsSealed && !type.IsAbstract && !type.IsGenericType && type.BaseType == typeof(object) && type.IsAutoLayout && (type.Attributes & TypeAttributes.BeforeFieldInit) != 0, "canonical public nonsealed class flags"); // 28
        Check(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0, "no class custom attributes or interfaces"); // 29
        var constructors = type.GetConstructors(declared);
        Check(constructors.Length == 1 && constructors[0].IsPublic && !constructors[0].IsStatic && !constructors[0].IsVirtual && constructors[0].IsSpecialName && constructors[0].GetCustomAttributesData().Count == 0, "single ordinary public constructor"); // 30
        var parameters = constructors[0].GetParameters();
        Check(parameters.Select(p => p.Name).SequenceEqual(new[] { "width", "height", "baseline" }) && parameters.Select(p => p.ParameterType).SequenceEqual(new[] { typeof(double), typeof(double), typeof(double) }), "exact constructor parameter names order and types"); // 31
        Check(parameters.All(p => !p.IsOptional && !p.HasDefaultValue && p.Attributes == ParameterAttributes.None && p.GetCustomAttributesData().Count == 0 && p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0), "required constructor parameters without attributes or modifiers"); // 32
        Check(type.GetConstructor(Type.EmptyTypes) is null, "no parameterless constructor"); // 33
        var properties = type.GetProperties(declared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Select(p => p.Name).SequenceEqual(new[] { "Baseline", "Height", "Width" }) && properties.All(p => p.PropertyType == typeof(double)), "exact three property names and types"); // 34
        Check(properties.All(p => p.GetSetMethod(true) is null && p.GetIndexParameters().Length == 0 && p.GetCustomAttributesData().Count == 0 && p.GetGetMethod(true) is { IsPublic: true, IsStatic: false, IsVirtual: false, IsAbstract: false, IsSpecialName: true }), "getter-only nonvirtual properties without attributes"); // 35
        var methods = type.GetMethods(declared);
        Check(methods.Length == 3 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "get_Baseline", "get_Height", "get_Width" }) && methods.All(m => m.ReturnType == typeof(double) && m.GetParameters().Length == 0 && m.GetCustomAttributesData().Count == 0), "only three declared public getter methods"); // 36
        Check(type.GetFields(declared).Length == 0 && type.GetEvents(declared).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 37
        Check(methods.All(m => m.ReturnParameter.Attributes == ParameterAttributes.None && m.ReturnParameter.GetCustomAttributesData().Count == 0 && m.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && m.ReturnParameter.GetOptionalCustomModifiers().Length == 0) && properties.All(p => p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0), "getter returns and properties have no attributes or custom modifiers"); // 38
        return checks;
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private sealed class DerivedMetrics : TextEmbeddedObjectMetrics
    {
        internal DerivedMetrics(double width, double height, double baseline)
            : base(width: width, height: height, baseline: baseline) { }
    }
}
