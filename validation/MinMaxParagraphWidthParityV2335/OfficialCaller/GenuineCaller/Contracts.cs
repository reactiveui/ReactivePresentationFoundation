using System.Reflection;
using System.Windows.Media.TextFormatting;

public static class MinMaxParagraphWidthOfficialCallerV2324
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        // Public consumers can only initialize the zero value. No public constructor is declared.
        MinMaxParagraphWidth zero = default;
        MinMaxParagraphWidth same = new();
        Check(zero.MinWidth == 0d, "default minimum width zero"); // 1
        Check(zero.MaxWidth == 0d, "default maximum width zero"); // 2
        Check(BitConverter.DoubleToInt64Bits(zero.MinWidth) == 0L, "default minimum positive zero bits"); // 3
        Check(BitConverter.DoubleToInt64Bits(zero.MaxWidth) == 0L, "default maximum positive zero bits"); // 4
        Check(same.MinWidth == 0d && same.MaxWidth == 0d, "implicit zero initialization getters"); // 5
        Check(zero.Equals(value: same), "typed Equals named value"); // 6
        IEquatable<MinMaxParagraphWidth> equatable = zero;
        Check(equatable.Equals(same), "IEquatable equality"); // 7
        object boxed = zero;
        Check(zero.Equals(obj: boxed), "object Equals named obj boxed value"); // 8
        Check(!zero.Equals(obj: (object?)null), "object Equals null false"); // 9
        Check(!zero.Equals(obj: new object()), "object Equals unrelated object false"); // 10
        Check(!zero.Equals(obj: 0d), "object Equals boxed double false"); // 11
        Check(boxed.GetType() == typeof(MinMaxParagraphWidth) && boxed.Equals(same), "boxed type and virtual equality"); // 12
        MinMaxParagraphWidth copy = (MinMaxParagraphWidth)boxed;
        Check(copy.Equals(value: zero), "unboxed typed equality"); // 13
        Check(zero == same, "equality operator true"); // 14
        Check(!(zero != same), "inequality operator false"); // 15
        Check(zero.GetHashCode() == 0, "default literal zero XOR hash"); // 16
        Check(boxed.GetHashCode() == 0, "boxed virtual hash zero"); // 17
        Check(EqualityComparer<MinMaxParagraphWidth>.Default.Equals(copy, same), "generic equality comparer"); // 18
        Check(EqualityComparer<MinMaxParagraphWidth>.Default.GetHashCode(copy) == 0, "generic comparer hash zero"); // 19
        Dictionary<MinMaxParagraphWidth, string> dictionary = new() { [zero] = "zero" };
        Check(dictionary.Count == 1 && dictionary[same] == "zero", "dictionary equivalent default key lookup"); // 20
        dictionary[same] = "replacement";
        Check(dictionary.Count == 1 && dictionary[zero] == "replacement", "dictionary equal key replacement"); // 21
        HashSet<MinMaxParagraphWidth> set = new() { zero, same, copy };
        Check(set.Count == 1 && set.Contains(default), "hash set deduplicates defaults"); // 22
        Check((new MinMaxParagraphWidth[1])[0] == zero, "array element zero initialization"); // 23

        Type type = typeof(MinMaxParagraphWidth);
        const BindingFlags publicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.IsPublic && type.IsValueType && type.IsSealed && !type.IsEnum && !type.IsGenericType && type.BaseType == typeof(ValueType) && type.IsLayoutSequential && (type.Attributes & TypeAttributes.BeforeFieldInit) != 0 && type.GetCustomAttributesData().Count == 0,
            "canonical public struct flags and attributes"); // 24
        Check(type.GetInterfaces().SequenceEqual(new[] { typeof(IEquatable<MinMaxParagraphWidth>) }), "single IEquatable interface"); // 25
        Check(type.GetConstructors(publicDeclared).Length == 0, "no declared public constructors including parameterless"); // 26
        var properties = type.GetProperties(publicDeclared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Length == 2 && properties[0].Name == "MaxWidth" && properties[1].Name == "MinWidth" && properties.All(p => p.PropertyType == typeof(double) && p.GetIndexParameters().Length == 0 && p.GetSetMethod(true) is null && p.GetGetMethod(true) is { IsPublic: true, IsStatic: false }), "two getter-only public double properties"); // 27
        var methods = type.GetMethods(publicDeclared);
        Check(methods.Length == 7 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "Equals", "Equals", "GetHashCode", "get_MaxWidth", "get_MinWidth", "op_Equality", "op_Inequality" }), "seven declared public methods"); // 28
        var typedEquals = type.GetMethod("Equals", new[] { type });
        var objectEquals = type.GetMethod("Equals", new[] { typeof(object) });
        Check(typedEquals is { IsPublic: true, IsStatic: false, IsVirtual: true, IsFinal: true } && typedEquals.ReturnType == typeof(bool) && typedEquals.GetParameters()[0].Name == "value" && objectEquals is { IsPublic: true, IsStatic: false, IsVirtual: true, IsFinal: false } && objectEquals.ReturnType == typeof(bool) && objectEquals.GetParameters()[0].Name == "obj", "typed value and object obj Equals signatures"); // 29
        var equality = type.GetMethod("op_Equality", new[] { type, type });
        var inequality = type.GetMethod("op_Inequality", new[] { type, type });
        Check(equality is { IsPublic: true, IsStatic: true, IsSpecialName: true } && inequality is { IsPublic: true, IsStatic: true, IsSpecialName: true } && new[] { equality, inequality }.All(m => m.ReturnType == typeof(bool) && m.GetParameters()[0].Name == "left" && m.GetParameters()[1].Name == "right"), "operator public signatures and parameter names"); // 30
        var hash = type.GetMethod("GetHashCode", Type.EmptyTypes);
        Check(hash is { IsPublic: true, IsStatic: false, IsVirtual: true, IsFinal: false } && hash.ReturnType == typeof(int), "hash override public signature"); // 31
        Check(type.GetFields(publicDeclared).Length == 0 && type.GetEvents(publicDeclared).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 32
        return checks;
    }
}
