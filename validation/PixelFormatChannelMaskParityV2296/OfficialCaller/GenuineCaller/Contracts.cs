using System.Reflection;
using System.Windows.Media;

// Genuine SDK consumer: only public default-valued construction is available.
// Nondefault internal byte-array cases belong to the separate actual-product fixture.
public static class PixelFormatChannelMaskOfficialCallerV2289
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        PixelFormatChannelMask value = default;
        PixelFormatChannelMask constructed = new PixelFormatChannelMask();
        IList<byte>? mask = value.Mask;
        Check(mask is null, "default Mask is null"); // 1
        Check(constructed.Mask is null, "public zero initialization Mask is null"); // 2
        Check(value.GetHashCode() == 0, "default hash zero"); // 3
        Check(constructed.GetHashCode() == 0, "public zero initialization hash zero"); // 4
        Check(!value.Equals(obj: null), "object Equals null"); // 5
        Check(!value.Equals(obj: new object()), "object Equals unrelated object"); // 6
        Check(value.Equals(obj: constructed), "object Equals boxed default"); // 7
        object boxed = value;
        Check(value.Equals(obj: boxed), "object Equals separately boxed default"); // 8
        Check(PixelFormatChannelMask.Equals(left: value, right: constructed), "static Equals named arguments"); // 9
        Check(PixelFormatChannelMask.Equals(right: value, left: constructed), "static Equals reversed named arguments"); // 10
        Check(value == constructed, "equality operator"); // 11
        Check(!(value != constructed), "inequality operator"); // 12
        Check(boxed.GetType() == typeof(PixelFormatChannelMask), "boxing preserves value type"); // 13
        Check(boxed.Equals(constructed), "boxed virtual Equals"); // 14
        Check(boxed.GetHashCode() == 0, "boxed virtual hash"); // 15
        PixelFormatChannelMask unboxed = (PixelFormatChannelMask)boxed;
        Check(unboxed.Mask is null && unboxed == value, "unboxing default value"); // 16
        var array = new PixelFormatChannelMask[2];
        Check(array[0].Mask is null && array[1].Mask is null, "array zero initialization"); // 17
        Check(array[0] == array[1] && array[0].Equals(obj: value), "array default equality"); // 18
        List<PixelFormatChannelMask> list = [value, constructed];
        Check(list.Count == 2 && list[0] == list[1] && list[0].Mask is null, "generic list value usage"); // 19
        PixelFormatChannelMask? optional = value;
        Check(optional.HasValue && optional.Value == value && default(PixelFormatChannelMask?) is null, "nullable value usage"); // 20
        Check(EqualityComparer<PixelFormatChannelMask>.Default.Equals(value, constructed), "generic default equality comparer"); // 21
        Dictionary<PixelFormatChannelMask, string> dictionary = new() { [value] = "default" };
        Check(dictionary.TryGetValue(constructed, out var text) && text == "default", "generic dictionary hash and equality"); // 22
        Type type = typeof(PixelFormatChannelMask);
        Check(type.IsValueType && type.IsPublic && type.IsSealed && !type.IsEnum && !type.IsGenericType &&
            type.BaseType == typeof(ValueType) && type.IsLayoutSequential &&
            (type.Attributes & TypeAttributes.BeforeFieldInit) != 0 && type.GetCustomAttributesData().Count == 0,
            "canonical public struct flags and attributes"); // 23
        Check(type.GetInterfaces().Length == 0, "no extra interfaces including IEquatable"); // 24
        Check(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0,
            "no declared public constructors"); // 25
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Check(properties.Length == 1 && properties[0].Name == "Mask" && properties[0].PropertyType == typeof(IList<byte>) &&
            properties[0].GetIndexParameters().Length == 0 && properties[0].GetSetMethod(true) is null &&
            properties[0].GetGetMethod(true) is { IsPublic: true, IsStatic: false } getter && getter.GetParameters().Length == 0,
            "single getter-only public instance IList<byte> Mask"); // 26
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Check(methods.Length == 6 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(
            new[] { "Equals", "Equals", "GetHashCode", "get_Mask", "op_Equality", "op_Inequality" }),
            "six declared public method names"); // 27
        const BindingFlags publicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.GetFields(publicDeclared).Length == 0 && type.GetEvents(publicDeclared).Length == 0 &&
            type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 28
        return checks;
    }
}
