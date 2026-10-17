// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root.
using System.Globalization;
using System.Reflection;
using System.Text.Json;

internal static class MetadataSemantics
{
    private const string Nullable = "System.Runtime.CompilerServices.NullableAttribute";
    private const string Context = "System.Runtime.CompilerServices.NullableContextAttribute";

    internal static string TypeFlags(Type type) => type.Attributes.ToString();

    internal static string Attributes(IList<CustomAttributeData> attributes, bool raw = false) => string.Join(";", attributes
        .Where(attribute => raw || (attribute.AttributeType.FullName != Nullable && attribute.AttributeType.FullName != Context))
        .Select(attribute => attribute.AttributeType.FullName
            + "(" + string.Join(",", attribute.ConstructorArguments.Select(Argument)) + ")"
            + "{" + string.Join(",", attribute.NamedArguments.Select(argument =>
                $"{(argument.IsField ? "field" : "property")}:{argument.MemberName}={Argument(argument.TypedValue)}").Order(StringComparer.Ordinal)) + "}")
        .Order(StringComparer.Ordinal));

    private static string Argument(CustomAttributeTypedArgument argument)
    {
        var value = argument.Value;
        var formatted = value switch
        {
            null => "null",
            IEnumerable<CustomAttributeTypedArgument> items => "[" + string.Join(",", items.Select(Argument)) + "]",
            Type type => type.FullName ?? type.Name,
            string text => JsonSerializer.Serialize(text),
            char character => ((int)character).ToString(CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };
        return $"{argument.ArgumentType.FullName}:{formatted}";
    }

    internal static string Nullability(ParameterInfo parameter) => Nullability(parameter.ParameterType, parameter.GetCustomAttributesData(), parameter.Member);

    internal static string Nullability(Type type, IList<CustomAttributeData> attributes, MemberInfo owner)
    {
        Console.WriteLine($"RAW USE ATTRIBUTES {owner.DeclaringType?.FullName}.{owner.Name} type={type}: {Attributes(attributes, raw: true)}");
        var annotation = attributes.FirstOrDefault(attribute => attribute.AttributeType.FullName == Nullable);
        var scalar = annotation?.ConstructorArguments[0].Value as byte?;
        var flags = annotation is null ? Array.Empty<byte>() : annotation.ConstructorArguments[0].Value is byte flag
            ? new[] { flag }
            : ((IEnumerable<CustomAttributeTypedArgument>)annotation.ConstructorArguments[0].Value!).Select(argument => (byte)argument.Value!).ToArray();
        var inherited = FindContext(owner);
        var index = 0;
        return Visit(type);

        string Visit(Type item)
        {
            if (item.IsByRef || item.IsPointer)
            {
                return Visit(item.GetElementType()!);
            }

            // The separate type signature preserves Nullable<T> itself. Its nullable
            // annotation traversal unwraps T without consuming a wrapper flag. Other
            // generic structs consume a placeholder before traversing their arguments;
            // non-generic value types consume none.
            if (item.IsGenericType && item.GetGenericTypeDefinition().FullName == "System.Nullable`1")
            {
                return Visit(item.GetGenericArguments()[0]);
            }

            var consumesFlag = !item.IsValueType || item.IsGenericType;
            var state = consumesFlag ? (scalar ?? (index < flags.Length ? flags[index] : inherited)) : (byte)0;
            if (consumesFlag)
            {
                index++;
            }

            var root = item.IsValueType ? string.Empty : state.ToString(CultureInfo.InvariantCulture);
            if (item.IsArray)
            {
                return root + "[" + Visit(item.GetElementType()!) + "]";
            }

            return item.IsGenericType ? root + "<" + string.Join(",", item.GetGenericArguments().Select(Visit)) + ">" : root;
        }
    }

    private static byte FindContext(MemberInfo owner)
    {
        for (MemberInfo? current = owner; current is not null; current = current.DeclaringType)
        {
            var context = current.GetCustomAttributesData().FirstOrDefault(attribute => attribute.AttributeType.FullName == Context);
            if (context is not null)
            {
                return (byte)context.ConstructorArguments[0].Value!;
            }
        }

        var module = owner.Module.GetCustomAttributesData().FirstOrDefault(attribute => attribute.AttributeType.FullName == Context);
        var assembly = owner.Module.Assembly.GetCustomAttributesData().FirstOrDefault(attribute => attribute.AttributeType.FullName == Context);
        return (byte?)module?.ConstructorArguments[0].Value ?? (byte?)assembly?.ConstructorArguments[0].Value ?? 0;
    }

    internal static void Record(MemberInfo member)
    {
        Console.WriteLine($"RAW ATTRIBUTES {member.DeclaringType?.FullName}.{member.Name}: {Attributes(member.GetCustomAttributesData(), raw: true)}");
    }
}

internal static class MetadataControls
{
    internal static bool Run(Func<MethodBase, string> format)
    {
        string Row(Type type, string name) => format(type.GetMethod(name)!).Replace(type.Name + ".", "Fixture.", StringComparison.Ordinal);
        var controls = new Dictionary<string, bool>
        {
            ["context-only value signature accepted"] = Row(typeof(Oblivious), "Value") == Row(typeof(Annotated), "Value"),
            ["oblivious to nonnull reference rejected"] = Row(typeof(Oblivious), "Reference") != Row(typeof(Annotated), "Reference"),
            ["nonnull to nullable reference rejected"] = Row(typeof(Annotated), "Reference") != Row(typeof(NullableReference), "Reference"),
            ["parameter rename rejected"] = Row(typeof(Annotated), "Reference") != Row(typeof(Renamed), "Reference"),
            ["extra public member rejected"] = !Rows(typeof(Annotated)).SequenceEqual(Rows(typeof(Extra))),
            ["type flags rejected"] = MetadataSemantics.TypeFlags(typeof(Annotated)) != MetadataSemantics.TypeFlags(typeof(SealedFixture)),
            ["implementation flags rejected"] = Row(typeof(Annotated), "Value") != Row(typeof(ImplementationChanged), "Value"),
            ["parameter default rejected"] = Row(typeof(DefaultOne), "Value") != Row(typeof(DefaultTwo), "Value"),
            ["required return modifier recorded"] = Row(typeof(ReadonlyReturn), "Value").Contains("required=System.Runtime.InteropServices.InAttribute", StringComparison.Ordinal),
            ["required return modifier rejected"] = Row(typeof(MutableReturn), "Value") != Row(typeof(ReadonlyReturn), "Value"),
        };
        foreach (var control in controls)
        {
            Console.WriteLine($"CONTROL {control.Key}: {control.Value}");
        }

        return controls.Values.All(static passed => passed);

        string[] Rows(Type type) => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(method => Row(type, method.Name)).Order(StringComparer.Ordinal).ToArray();
    }

#nullable disable
    private class Oblivious
    {
        public int Value(int value) => value;
        public void Reference(string value) { }
    }
#nullable enable
    private class Annotated
    {
        public int Value(int value) => value;
        public void Reference(string value) { }
    }

    private class NullableReference
    {
        public void Reference(string? value) { }
    }

    private class Renamed
    {
        public void Reference(string renamed) { }
    }

    private class Extra
    {
        public int Value(int value) => value;
        public void Reference(string value) { }
        public void Added() { }
    }

    private sealed class SealedFixture
    {
    }

    private class ImplementationChanged
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public int Value(int value) => value;
    }

    private class DefaultOne
    {
        public int Value(int value = 1) => value;
    }

    private class DefaultTwo
    {
        public int Value(int value = 2) => value;
    }

    private class MutableReturn
    {
        private int value;
        public ref int Value() => ref value;
    }

    private class ReadonlyReturn
    {
        private int value;
        public ref readonly int Value() => ref value;
    }
}
