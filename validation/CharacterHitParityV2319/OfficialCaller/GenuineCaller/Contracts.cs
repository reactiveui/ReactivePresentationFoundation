using System.Reflection;
using System.Windows.Media.TextFormatting;

public static class CharacterHitOfficialCallerV2306
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        CharacterHit zero = default;
        CharacterHit hit = new(firstCharacterIndex: 12, trailingLength: 5);
        CharacterHit same = new(trailingLength: 5, firstCharacterIndex: 12);
        CharacterHit otherFirst = new(13, 5);
        CharacterHit otherTrailing = new(12, 6);
        CharacterHit negativeFirst = new(-1, 2);
        CharacterHit negativeTrailing = new(2, -1);
        CharacterHit extremes = new(int.MinValue, int.MaxValue);
        CharacterHit reverseExtremes = new(int.MaxValue, int.MinValue);
        Check(zero.FirstCharacterIndex == 0, "default first index zero"); // 1
        Check(zero.TrailingLength == 0, "default trailing length zero"); // 2
        Check(new CharacterHit() == zero, "public zero initialization"); // 3
        Check(hit.FirstCharacterIndex == 12, "named constructor first index"); // 4
        Check(hit.TrailingLength == 5, "named constructor trailing length"); // 5
        Check(same == hit, "reversed named constructor arguments"); // 6
        Check(negativeFirst.FirstCharacterIndex == -1 && negativeFirst.TrailingLength == 2, "negative first index accepted"); // 7
        Check(negativeTrailing.FirstCharacterIndex == 2 && negativeTrailing.TrailingLength == -1, "negative trailing length accepted"); // 8
        Check(extremes.FirstCharacterIndex == int.MinValue && extremes.TrailingLength == int.MaxValue, "minimum first maximum trailing accepted"); // 9
        Check(reverseExtremes.FirstCharacterIndex == int.MaxValue && reverseExtremes.TrailingLength == int.MinValue, "maximum first minimum trailing accepted"); // 10
        CharacterHit bothNegative = new(-7, -9);
        Check(bothNegative.FirstCharacterIndex == -7 && bothNegative.TrailingLength == -9, "both negative components accepted"); // 11
        Check(hit.Equals(obj: same), "typed Equals named obj equal"); // 12
        Check(!hit.Equals(obj: otherFirst), "typed Equals distinguishes first index"); // 13
        Check(!hit.Equals(obj: otherTrailing), "typed Equals distinguishes trailing length"); // 14
        IEquatable<CharacterHit> equatable = hit;
        Check(equatable.Equals(same), "IEquatable equal"); // 15
        Check(!equatable.Equals(otherTrailing), "IEquatable unequal"); // 16
        object boxed = hit;
        Check(hit.Equals(obj: boxed), "object Equals boxed equal"); // 17
        Check(!hit.Equals(obj: (object?)null), "object Equals null"); // 18
        Check(!hit.Equals(obj: new object()) && !hit.Equals(obj: 12), "object Equals unrelated types"); // 19
        Check(boxed.GetType() == typeof(CharacterHit) && boxed.Equals(same) && !boxed.Equals(otherFirst), "boxed virtual equality"); // 20
        CharacterHit copy = (CharacterHit)boxed;
        hit = new(99, 100);
        Check(copy == same && ((CharacterHit)boxed) == same, "unboxing and independent value copy"); // 21
        Check(copy == same, "equality operator equal"); // 22
        Check(!(copy != same), "inequality operator equal"); // 23
        Check(!(copy == otherFirst), "equality operator first differs"); // 24
        Check(copy != otherTrailing, "inequality operator trailing differs"); // 25
        Check(zero.GetHashCode() == 0, "default XOR hash"); // 26
        Check(copy.GetHashCode() == 9, "12 XOR 5 hash"); // 27
        Check(negativeFirst.GetHashCode() == -3 && negativeTrailing.GetHashCode() == -3, "signed XOR hash and swapped collision"); // 28
        Check(extremes.GetHashCode() == -1 && reverseExtremes.GetHashCode() == -1, "extreme XOR hashes"); // 29
        Dictionary<CharacterHit, string> dictionary = new() { [copy] = "hit", [negativeFirst] = "first", [negativeTrailing] = "trailing" };
        Check(dictionary.Count == 3 && dictionary[same] == "hit" && dictionary[negativeFirst] == "first" && dictionary[negativeTrailing] == "trailing", "dictionary equivalent key and unequal colliding keys"); // 30
        Check(EqualityComparer<CharacterHit>.Default.Equals(copy, same) && !EqualityComparer<CharacterHit>.Default.Equals(copy, otherTrailing), "generic equality comparer"); // 31
        Check(boxed.GetHashCode() == 9 && (new CharacterHit[1])[0] == zero, "boxed virtual hash and array zero initialization"); // 32

        Type type = typeof(CharacterHit);
        const BindingFlags publicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.IsPublic && type.IsValueType && type.IsSealed && !type.IsEnum && !type.IsGenericType && type.BaseType == typeof(ValueType) && type.IsLayoutSequential && (type.Attributes & TypeAttributes.BeforeFieldInit) != 0 && type.GetCustomAttributesData().Count == 0,
            "canonical public struct flags and attributes"); // 33
        Check(type.GetInterfaces().SequenceEqual(new[] { typeof(IEquatable<CharacterHit>) }), "single IEquatable interface"); // 34
        var constructors = type.GetConstructors(publicDeclared);
        var parameters = constructors.Length == 1 ? constructors[0].GetParameters() : Array.Empty<ParameterInfo>();
        Check(constructors.Length == 1 && parameters.Length == 2 && parameters[0].Name == "firstCharacterIndex" && parameters[1].Name == "trailingLength" && parameters.All(p => p.ParameterType == typeof(int) && !p.IsOptional && !p.HasDefaultValue), "single two-int constructor with canonical parameter names"); // 35
        var properties = type.GetProperties(publicDeclared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Length == 2 && properties[0].Name == "FirstCharacterIndex" && properties[1].Name == "TrailingLength" && properties.All(p => p.PropertyType == typeof(int) && p.GetIndexParameters().Length == 0 && p.GetSetMethod(true) is null && p.GetGetMethod(true) is { IsPublic: true, IsStatic: false }), "two getter-only public int properties"); // 36
        var methods = type.GetMethods(publicDeclared);
        Check(methods.Length == 7 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "Equals", "Equals", "GetHashCode", "get_FirstCharacterIndex", "get_TrailingLength", "op_Equality", "op_Inequality" }), "seven declared public method names"); // 37
        var typedEquals = type.GetMethod("Equals", new[] { type });
        var objectEquals = type.GetMethod("Equals", new[] { typeof(object) });
        Check(typedEquals is { IsPublic: true, IsStatic: false, IsVirtual: true, IsFinal: true } && typedEquals.ReturnType == typeof(bool) && typedEquals.GetParameters()[0].Name == "obj" && objectEquals is { IsPublic: true, IsStatic: false, IsVirtual: true, IsFinal: false } && objectEquals.ReturnType == typeof(bool) && objectEquals.GetParameters()[0].Name == "obj", "typed and object Equals signatures"); // 38
        var equality = type.GetMethod("op_Equality", new[] { type, type });
        var inequality = type.GetMethod("op_Inequality", new[] { type, type });
        var hash = type.GetMethod("GetHashCode", Type.EmptyTypes);
        Check(equality is { IsPublic: true, IsStatic: true, IsSpecialName: true } && inequality is { IsPublic: true, IsStatic: true, IsSpecialName: true } && new[] { equality, inequality }.All(m => m.ReturnType == typeof(bool) && m.GetParameters()[0].Name == "left" && m.GetParameters()[1].Name == "right") && hash is { IsPublic: true, IsStatic: false, IsVirtual: true } && hash.ReturnType == typeof(int), "operators and hash public signatures"); // 39
        Check(type.GetFields(publicDeclared).Length == 0 && type.GetEvents(publicDeclared).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 40
        return checks;
    }
}
