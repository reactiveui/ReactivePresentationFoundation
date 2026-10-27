using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Controls;

// Supplement api340's member/slot inventory with metadata that affects source callers.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Type type = new ItemsControl().Items.GetType();
        Console.WriteLine($"TYPE {Name(type)} abstract={type.IsAbstract} sealed={type.IsSealed} layout=0x{(int)(type.Attributes & TypeAttributes.LayoutMask):X}");
        PrintAttributes("TYPE", type.GetCustomAttributesData());
        PrintGenerics("TYPE", type.GetGenericArguments());
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        foreach (MemberInfo member in type.GetMembers(flags).Where(Exposed).OrderBy(Key, StringComparer.Ordinal))
        {
            string key = Key(member);
            Console.WriteLine($"MEMBER {key}");
            PrintAttributes(key, member.GetCustomAttributesData());
            if (member is MethodBase method)
            {
                Console.WriteLine($"  FLAGS {method.Attributes} calling={method.CallingConvention}");
                foreach (ParameterInfo parameter in method.GetParameters()) PrintParameter(key, parameter);
                if (method is MethodInfo info)
                {
                    PrintParameter(key, info.ReturnParameter);
                    PrintGenerics(key, info.GetGenericArguments());
                }
            }
            if (member is PropertyInfo property)
                Console.WriteLine($"  MODIFIERS required={Types(property.GetRequiredCustomModifiers())} optional={Types(property.GetOptionalCustomModifiers())}");
            if (member is FieldInfo field)
            {
                Console.WriteLine($"  FIELD flags={field.Attributes} required={Types(field.GetRequiredCustomModifiers())} optional={Types(field.GetOptionalCustomModifiers())}");
                if (field.IsLiteral) Console.WriteLine($"  CONSTANT {Value(field.GetRawConstantValue())}");
            }
        }
    }

    private static bool Visible(MethodBase? method) => method is not null && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly || method.IsFamilyAndAssembly);
    private static bool Exposed(MemberInfo member) => member switch
    {
        MethodBase method => Visible(method),
        PropertyInfo property => Visible(property.GetMethod) || Visible(property.SetMethod),
        EventInfo evt => Visible(evt.AddMethod) || Visible(evt.RemoveMethod) || Visible(evt.RaiseMethod),
        FieldInfo field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly || field.IsFamilyAndAssembly,
        _ => false,
    };

    private static string Key(MemberInfo member)
    {
        string prefix = $"{Name(member.DeclaringType)}::{member.MemberType}:{member.Name}";
        return member switch
        {
            MethodBase method => $"{prefix}`{(method is MethodInfo info ? info.GetGenericArguments().Length : 0)}({string.Join(",", method.GetParameters().Select(p => Name(p.ParameterType)))})",
            PropertyInfo property => $"{prefix}[{string.Join(",", property.GetIndexParameters().Select(p => Name(p.ParameterType)))}]:{Name(property.PropertyType)}",
            FieldInfo field => $"{prefix}:{Name(field.FieldType)}",
            EventInfo evt => $"{prefix}:{Name(evt.EventHandlerType)}",
            _ => prefix,
        };
    }

    private static void PrintParameter(string owner, ParameterInfo parameter)
    {
        string label = parameter.Position < 0 ? "RETURN" : $"PARAM {parameter.Position}";
        Console.WriteLine($"  {label} {Name(parameter.ParameterType)} {parameter.Name} flags={parameter.Attributes} hasDefault={parameter.HasDefaultValue}{(parameter.HasDefaultValue ? " default=" + Value(parameter.RawDefaultValue) : "")} required={Types(parameter.GetRequiredCustomModifiers())} optional={Types(parameter.GetOptionalCustomModifiers())}");
        PrintAttributes($"{owner}:{label}", parameter.GetCustomAttributesData());
    }

    private static void PrintGenerics(string owner, IEnumerable<Type> arguments)
    {
        foreach (Type argument in arguments.Where(t => t.IsGenericParameter))
        {
            Console.WriteLine($"  GENERIC {argument.GenericParameterPosition}:{argument.Name} flags={argument.GenericParameterAttributes} constraints={Types(argument.GetGenericParameterConstraints())}");
            PrintAttributes($"{owner}:GENERIC:{argument.GenericParameterPosition}", argument.GetCustomAttributesData());
        }
    }

    private static void PrintAttributes(string owner, IEnumerable<CustomAttributeData> attributes)
    {
        foreach (string attribute in attributes.Select(Attribute).Order(StringComparer.Ordinal))
            Console.WriteLine($"  ATTR {owner} {attribute}");
    }

    private static string Attribute(CustomAttributeData attribute) =>
        $"{Name(attribute.AttributeType)}({string.Join(",", attribute.ConstructorArguments.Select(Argument))}){{{string.Join(",", attribute.NamedArguments.OrderBy(a => a.MemberName, StringComparer.Ordinal).Select(a => $"{(a.IsField ? "field" : "property")}:{a.MemberName}={Argument(a.TypedValue)}"))}}}";

    private static string Argument(CustomAttributeTypedArgument argument) => $"{Name(argument.ArgumentType)}:{Value(argument.Value)}";
    private static string Value(object? value) => value switch
    {
        null => "null",
        Type type => "typeof(" + Name(type) + ")",
        string text => JsonSerializer.Serialize(text),
        char character => "char:" + ((int)character).ToString(CultureInfo.InvariantCulture),
        CustomAttributeTypedArgument typed => Argument(typed),
        IEnumerable<CustomAttributeTypedArgument> array => "[" + string.Join(",", array.Select(Argument)) + "]",
        Missing => "<missing>",
        DBNull => "<dbnull>",
        IFormattable formatted => formatted.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "null",
    };

    private static string Types(IEnumerable<Type> types) => "[" + string.Join(",", types.Select(Name).Order(StringComparer.Ordinal)) + "]";
    private static string Name(Type? type)
    {
        if (type is null) return "<none>";
        if (type.IsByRef) return Name(type.GetElementType()) + "&";
        if (type.IsPointer) return Name(type.GetElementType()) + "*";
        if (type.IsArray) return Name(type.GetElementType()) + "[" + (type.IsSZArray ? "" : type.GetArrayRank() == 1 ? "*" : new string(',', type.GetArrayRank() - 1)) + "]";
        if (type.IsGenericParameter) return (type.DeclaringMethod is null ? "!" : "!!") + type.GenericParameterPosition;
        if (type.IsGenericType) return type.GetGenericTypeDefinition().FullName + "<" + string.Join(",", type.GetGenericArguments().Select(Name)) + ">";
        return type.FullName ?? type.Name;
    }
}
