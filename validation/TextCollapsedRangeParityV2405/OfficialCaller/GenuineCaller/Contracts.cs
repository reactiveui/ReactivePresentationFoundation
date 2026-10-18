using System.Reflection;
using System.Windows.Media.TextFormatting;

public static class TextCollapsedRangeOfficialCallerV2370
{
    public static int Observe()
    {
        int checks = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"Check {checks + 1}: {label}");
            checks++;
        }

        // There is no genuine public constructor or accessible public factory.
        // Only this null path executes. The non-null helper path below supplies
        // compile-time getter signatures, not populated-value runtime evidence.
        TextCollapsedRange? absent = default;
        Check(absent is null && ReadNullableRange(absent) is null, "nullable default reference passes through typed helper as absent"); // 1

        Type type = typeof(TextCollapsedRange);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Check(type.FullName == "System.Windows.Media.TextFormatting.TextCollapsedRange" && type.Namespace == "System.Windows.Media.TextFormatting", "canonical namespace and type name"); // 2
        Check(type.IsClass && !type.IsValueType && !type.IsAbstract && !type.IsGenericType && type.BaseType == typeof(object) && type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit), "exact public sealed class flags and object base"); // 3
        Check(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0, "no class custom attributes or interfaces"); // 4
        Check(type.GetConstructors(declared).Length == 0, "no public instance or static constructor"); // 5

        var properties = type.GetProperties(declared).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
        Check(properties.Select(p => p.Name).SequenceEqual(new[] { "Length", "TextSourceCharacterIndex", "Width" }) && properties.Select(p => p.PropertyType).SequenceEqual(new[] { typeof(int), typeof(int), typeof(double) }), "exact public property names and types"); // 6
        Check(properties.All(p => p.Attributes == PropertyAttributes.None && p.GetIndexParameters().Length == 0 && p.GetCustomAttributesData().Count == 0 && p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0), "ordinary nonindexed properties without attributes or custom modifiers"); // 7
        Check(properties.All(p => p.CanRead && !p.CanWrite && p.GetSetMethod() is null && p.GetGetMethod() is { IsPublic: true, IsStatic: false, IsVirtual: false, IsAbstract: false, IsFinal: false, IsSpecialName: true }), "getter-only public nonvirtual instance properties"); // 8

        var methods = type.GetMethods(declared);
        Check(methods.Length == 3 && methods.Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(new[] { "get_Length", "get_TextSourceCharacterIndex", "get_Width" }) && methods.All(m => m.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName) && m.GetMethodImplementationFlags() == MethodImplAttributes.IL && m.CallingConvention == (CallingConventions.Standard | CallingConventions.HasThis) && !m.IsGenericMethod && m.GetParameters().Length == 0 && m.GetCustomAttributesData().Count == 0), "exact three ordinary public getter method signatures and flags"); // 9
        Check(methods.All(m => m.ReturnType == (m.Name == "get_Width" ? typeof(double) : typeof(int)) && m.ReturnParameter.Attributes == ParameterAttributes.None && m.ReturnParameter.GetCustomAttributesData().Count == 0 && m.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && m.ReturnParameter.GetOptionalCustomModifiers().Length == 0), "getter return types without attributes or custom modifiers"); // 10
        var nullability = new NullabilityInfoContext();
        Check(properties.All(p => nullability.Create(p).ReadState == NullabilityState.NotNull && nullability.Create(p).WriteState == NullabilityState.Unknown) && methods.All(m => nullability.Create(m.ReturnParameter).ReadState == NullabilityState.NotNull && nullability.Create(m.ReturnParameter).WriteState == NullabilityState.NotNull), "canonical value-type getter and readonly-property nullability"); // 11
        Check(type.GetFields(declared).Length == 0 && type.GetEvents(declared).Length == 0 && type.GetNestedTypes(BindingFlags.Public).Length == 0, "no public fields events or nested types"); // 12
        return checks;
    }

    // These independently specified result types force each genuine SDK getter
    // signature to compile. No TextCollapsedRange instance is manufactured.
    private static (int TextSourceCharacterIndex, int Length, double Width)? ReadNullableRange(TextCollapsedRange? value)
    {
        if (value is null) return null;
        return (value.TextSourceCharacterIndex, value.Length, value.Width);
    }
}
