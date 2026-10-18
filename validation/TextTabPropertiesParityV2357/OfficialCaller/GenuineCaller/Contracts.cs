using System.Reflection;
using System.Windows.Media.TextFormatting;

public static class TextTabPropertiesOfficialCallerV2345
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        TextTabProperties left = new(alignment: TextTabAlignment.Left, location: 12.5, tabLeader: 46, aligningChar: 44);
        Check(left.Alignment == TextTabAlignment.Left, "named constructor alignment getter"); // 1
        Check(left.Location == 12.5, "named constructor location getter"); // 2
        Check(left.TabLeader == 46, "named constructor tabLeader getter"); // 3
        Check(left.AligningCharacter == 44, "named constructor aligningChar getter"); // 4
        TextTabProperties center = new(alignment: TextTabAlignment.Center, location: 2.5, tabLeader: 45, aligningChar: 58);
        Check(center.Alignment == TextTabAlignment.Center && center.Location == 2.5 && center.TabLeader == 45 && center.AligningCharacter == 58, "center all getters"); // 5
        TextTabProperties right = new(alignment: TextTabAlignment.Right, location: -3.5, tabLeader: 95, aligningChar: 59);
        Check(right.Alignment == TextTabAlignment.Right && right.Location == -3.5 && right.TabLeader == 95 && right.AligningCharacter == 59, "right all getters negative location"); // 6
        TextTabProperties character = new(alignment: TextTabAlignment.Character, location: 7.25, tabLeader: 183, aligningChar: 46);
        Check(character.Alignment == TextTabAlignment.Character && character.Location == 7.25 && character.TabLeader == 183 && character.AligningCharacter == 46, "character all getters"); // 7
        TextTabProperties undefinedNegative = new(alignment: (TextTabAlignment)(-1), location: -1, tabLeader: -1, aligningChar: -2);
        Check((int)undefinedNegative.Alignment == -1 && undefinedNegative.Location == -1 && undefinedNegative.TabLeader == -1 && undefinedNegative.AligningCharacter == -2, "undefined negative enum and signed ints accepted"); // 8
        TextTabProperties undefinedMax = new(alignment: (TextTabAlignment)int.MaxValue, location: 1, tabLeader: int.MinValue, aligningChar: int.MaxValue);
        Check((int)undefinedMax.Alignment == int.MaxValue, "undefined maximum enum accepted"); // 9
        Check(undefinedMax.TabLeader == int.MinValue, "minimum signed tab leader preserved"); // 10
        Check(undefinedMax.AligningCharacter == int.MaxValue, "maximum signed aligning character preserved"); // 11
        TextTabProperties extremes = new(alignment: (TextTabAlignment)int.MinValue, location: -double.Epsilon, tabLeader: int.MaxValue, aligningChar: int.MinValue);
        Check((int)extremes.Alignment == int.MinValue && extremes.TabLeader == int.MaxValue && extremes.AligningCharacter == int.MinValue, "opposite int extremes accepted"); // 12
        TextTabProperties outsideCharacters = new(alignment: TextTabAlignment.Left, location: 0, tabLeader: 0x110000, aligningChar: 0xD800);
        Check(outsideCharacters.TabLeader == 0x110000 && outsideCharacters.AligningCharacter == 0xD800, "no Unicode scalar validation"); // 13
        TextTabProperties positiveZero = new(alignment: TextTabAlignment.Left, location: 0d, tabLeader: 0, aligningChar: 0);
        Check(BitConverter.DoubleToInt64Bits(positiveZero.Location) == 0L && positiveZero.TabLeader == 0 && positiveZero.AligningCharacter == 0, "positive zero bits and zero integers"); // 14
        TextTabProperties negativeZero = new(alignment: TextTabAlignment.Left, location: BitConverter.Int64BitsToDouble(long.MinValue), tabLeader: 0, aligningChar: 0);
        Check(BitConverter.DoubleToInt64Bits(negativeZero.Location) == long.MinValue, "negative zero bits preserved"); // 15
        TextTabProperties positiveInfinity = new(alignment: TextTabAlignment.Center, location: double.PositiveInfinity, tabLeader: -3, aligningChar: -4);
        Check(BitConverter.DoubleToInt64Bits(positiveInfinity.Location) == 0x7ff0000000000000L, "positive infinity accepted unchanged"); // 16
        TextTabProperties negativeInfinity = new(alignment: TextTabAlignment.Right, location: double.NegativeInfinity, tabLeader: -5, aligningChar: -6);
        Check(BitConverter.DoubleToInt64Bits(negativeInfinity.Location) == unchecked((long)0xfff0000000000000UL), "negative infinity accepted unchanged"); // 17
        TextTabProperties nan = new(alignment: TextTabAlignment.Character, location: BitConverter.Int64BitsToDouble(0x7ff8000000000042L), tabLeader: 1, aligningChar: 2);
        Check(double.IsNaN(nan.Location), "NaN accepted"); // 18
        Check(BitConverter.DoubleToInt64Bits(nan.Location) == 0x7ff8000000000042L, "positive quiet NaN payload preserved"); // 19
        TextTabProperties negativeNan = new(alignment: TextTabAlignment.Left, location: BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000023UL)), tabLeader: 3, aligningChar: 4);
        Check(BitConverter.DoubleToInt64Bits(negativeNan.Location) == unchecked((long)0xfff8000000000023UL), "negative quiet NaN payload preserved"); // 20
        TextTabProperties tiny = new(alignment: TextTabAlignment.Left, location: double.Epsilon, tabLeader: 0, aligningChar: 0);
        Check(BitConverter.DoubleToInt64Bits(tiny.Location) == 1L, "positive subnormal preserved"); // 21
        Check(BitConverter.DoubleToInt64Bits(extremes.Location) == unchecked((long)0x8000000000000001UL), "negative subnormal preserved"); // 22
        TextTabProperties maximum = new(alignment: TextTabAlignment.Right, location: double.MaxValue, tabLeader: 0, aligningChar: 0);
        Check(BitConverter.DoubleToInt64Bits(maximum.Location) == 0x7fefffffffffffffL, "maximum finite location preserved"); // 23
        TextTabProperties minimum = new(alignment: TextTabAlignment.Right, location: double.MinValue, tabLeader: 0, aligningChar: 0);
        Check(BitConverter.DoubleToInt64Bits(minimum.Location) == unchecked((long)0xffefffffffffffffUL), "minimum finite location preserved"); // 24
        TextTabProperties alias = left;
        Check(ReferenceEquals(left, alias), "assignment copies reference identity"); // 25
        Check(left.Equals(alias) && ((object)left).Equals(alias), "inherited equality accepts same reference"); // 26
        TextTabProperties distinct = new(alignment: TextTabAlignment.Left, location: 12.5, tabLeader: 46, aligningChar: 44);
        Check(!ReferenceEquals(left, distinct) && !left.Equals(distinct), "equal constructor values retain distinct object identity"); // 27
        Check(!left.Equals(null) && !left.Equals(new object()) && alias.Alignment == left.Alignment && alias.Location == left.Location && alias.TabLeader == left.TabLeader && alias.AligningCharacter == left.AligningCharacter, "reference equality rejection and alias getters"); // 28

        Type type = typeof(TextTabProperties);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.IsPublic && type.IsClass && !type.IsValueType && !type.IsSealed && !type.IsAbstract && !type.IsGenericType && type.BaseType == typeof(object) && type.IsAutoLayout && (type.Attributes & TypeAttributes.BeforeFieldInit) != 0, "canonical public nonsealed class flags"); // 29
        Check(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0, "no class custom attributes or interfaces"); // 30
        var constructors = type.GetConstructors(declared);
        Check(constructors.Length == 1 && constructors[0].IsPublic && !constructors[0].IsStatic && !constructors[0].IsVirtual && constructors[0].IsSpecialName && constructors[0].GetCustomAttributesData().Count == 0, "single ordinary public constructor"); // 31
        var parameters = constructors[0].GetParameters();
        Check(parameters.Select(p => p.Name).SequenceEqual(new[] { "alignment", "location", "tabLeader", "aligningChar" }) && parameters.Select(p => p.ParameterType).SequenceEqual(new[] { typeof(TextTabAlignment), typeof(double), typeof(int), typeof(int) }), "exact four constructor names order and types"); // 32
        Check(parameters.All(p => !p.IsOptional && !p.HasDefaultValue && p.Attributes == ParameterAttributes.None && p.GetCustomAttributesData().Count == 0 && p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0), "required constructor parameters without attributes or modifiers"); // 33
        Check(type.GetConstructor(Type.EmptyTypes) is null, "no parameterless constructor"); // 34
        var properties = type.GetProperties(declared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Select(p => p.Name).SequenceEqual(new[] { "AligningCharacter", "Alignment", "Location", "TabLeader" }) && properties.Select(p => p.PropertyType).SequenceEqual(new[] { typeof(int), typeof(TextTabAlignment), typeof(double), typeof(int) }), "exact four property names and types"); // 35
        Check(properties.All(p => p.GetSetMethod(true) is null && p.GetIndexParameters().Length == 0 && p.GetCustomAttributesData().Count == 0 && p.GetGetMethod(true) is { IsPublic: true, IsStatic: false, IsVirtual: false, IsAbstract: false, IsSpecialName: true }), "getter-only nonvirtual properties without attributes"); // 36
        var methods = type.GetMethods(declared);
        Check(methods.Length == 4 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "get_AligningCharacter", "get_Alignment", "get_Location", "get_TabLeader" }) && methods.All(m => m.GetParameters().Length == 0 && m.GetCustomAttributesData().Count == 0), "only four declared public getter methods"); // 37
        Check(type.GetFields(declared).Length == 0 && type.GetEvents(declared).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 38
        Check((int)TextTabAlignment.Left == 0 && (int)TextTabAlignment.Center == 1 && (int)TextTabAlignment.Right == 2 && (int)TextTabAlignment.Character == 3 && Enum.GetUnderlyingType(typeof(TextTabAlignment)) == typeof(int), "existing alignment enum exact int constants"); // 39
        Check(Enum.GetNames<TextTabAlignment>().SequenceEqual(new[] { "Left", "Center", "Right", "Character" }) && typeof(TextTabAlignment).IsPublic && typeof(TextTabAlignment).IsEnum && typeof(TextTabAlignment).IsSealed && typeof(TextTabAlignment).GetCustomAttributesData().Count == 0, "existing enum bounded names flags and no Flags attribute"); // 40
        return checks;
    }
}
