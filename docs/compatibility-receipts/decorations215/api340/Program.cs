using System.Reflection;
using System.Windows.Controls;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Type type = new ItemsControl().Items.GetType();
        Console.WriteLine($"TYPE {TypeName(type)}");
        Console.WriteLine($"BASE {TypeName(type.BaseType)}");
        Console.WriteLine("INTERFACES");
        foreach (Type iface in type.GetInterfaces().OrderBy(TypeName, StringComparer.Ordinal)) Console.WriteLine($"  {TypeName(iface)}");
        Console.WriteLine("TYPE-ATTRIBUTES");
        foreach (string attr in Attributes(type)) Console.WriteLine($"  {attr}");
        Console.WriteLine("MEMBERS-DECLARED-AND-EFFECTIVE");
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
        foreach (MemberInfo member in type.GetMembers(flags | BindingFlags.DeclaredOnly).Where(IsExposed).OrderBy(MemberLine, StringComparer.Ordinal))
            PrintMember("DECLARED", member);
        foreach (MemberInfo member in type.GetMembers(flags).Where(m => m.DeclaringType != type && IsExposed(m)).OrderBy(MemberLine, StringComparer.Ordinal))
            PrintMember("INHERITED", member);
        Console.WriteLine("EXPLICIT-INTERFACE-MAPS");
        foreach (Type iface in type.GetInterfaces().OrderBy(TypeName, StringComparer.Ordinal))
        {
            try
            {
                InterfaceMapping map = type.GetInterfaceMap(iface);
                for (int i = 0; i < map.InterfaceMethods.Length; i++)
                    if (map.TargetMethods[i].IsPrivate || map.TargetMethods[i].Name.Contains('.', StringComparison.Ordinal))
                        Console.WriteLine($"  {MethodLine(map.InterfaceMethods[i])} => {TypeName(map.TargetMethods[i].DeclaringType)}::{MethodLine(map.TargetMethods[i])}");
            }
            catch (ArgumentException) { }
        }
    }

    private static void PrintMember(string source, MemberInfo member)
    {
        string kind = member switch { MethodInfo => "METHOD", ConstructorInfo => "CTOR", PropertyInfo => "PROPERTY", EventInfo => "EVENT", FieldInfo => "FIELD", _ => "MEMBER" };
        Console.WriteLine($"  {source} {kind} {MemberLine(member)}");
        foreach (string attr in Attributes(member)) Console.WriteLine($"    ATTR {attr}");
    }

    private static bool IsExposed(MemberInfo m) => m switch
    {
        MethodBase b => Visibility(b),
        PropertyInfo p => Visibility(p.GetMethod ?? p.SetMethod),
        EventInfo e => Visibility(e.AddMethod ?? e.RemoveMethod ?? e.RaiseMethod),
        FieldInfo f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly,
        _ => false
    };
    private static bool Visibility(MethodBase? m) => m is not null && (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly);
    private static string MemberLine(MemberInfo m)
    {
        string vis = m switch { MethodBase b => Vis(b), PropertyInfo p => Vis(p.GetMethod ?? p.SetMethod), EventInfo e => Vis(e.AddMethod ?? e.RemoveMethod ?? e.RaiseMethod), FieldInfo f => Vis(f), _ => "?" };
        string signature = m switch
        {
            MethodInfo mi => MethodLine(mi),
            ConstructorInfo ci => $".ctor({Parameters(ci.GetParameters())})",
            PropertyInfo p => $"{TypeName(p.PropertyType)} {p.Name}[{Parameters(p.GetIndexParameters())}] {{ {(p.GetMethod is null ? "" : "get; ")}{(p.SetMethod is null ? "" : "set;")} }}",
            EventInfo e => $"{TypeName(e.EventHandlerType)} {e.Name}",
            FieldInfo f => $"{TypeName(f.FieldType)} {f.Name}",
            _ => m.Name
        };
        return $"{vis} {signature}";
    }
    private static string MethodLine(MethodInfo m) => $"{(m.IsStatic ? "static " : "")}{TypeName(m.ReturnType)} {m.Name}{(m.IsGenericMethodDefinition ? "<" + string.Join(",", m.GetGenericArguments().Select(x => x.Name)) + ">" : "")}({Parameters(m.GetParameters())}) [virtual={m.IsVirtual},final={m.IsFinal},abstract={m.IsAbstract}]";
    private static string Parameters(ParameterInfo[] ps) => string.Join(", ", ps.Select(p => $"{(p.IsOut ? "out " : p.ParameterType.IsByRef ? (p.IsIn ? "in " : "ref ") : "")}{TypeName(p.ParameterType)} {p.Name}{(p.IsOptional ? "?" : "")}"));
    private static string Vis(MethodBase? m) => m is null ? "?" : m.IsPublic ? "public" : m.IsFamilyOrAssembly ? "protected internal" : m.IsFamily ? "protected" : "?";
    private static string Vis(FieldInfo f) => f.IsPublic ? "public" : f.IsFamilyOrAssembly ? "protected internal" : f.IsFamily ? "protected" : "?";
    private static string TypeName(Type? t)
    {
        if (t is null) return "<none>";
        if (t.IsByRef) return TypeName(t.GetElementType()) + "&";
        if (t.IsPointer) return TypeName(t.GetElementType()) + "*";
        if (t.IsArray) return TypeName(t.GetElementType()) + "[" + new string(',', t.GetArrayRank() - 1) + "]";
        if (t.IsGenericParameter) return t.Name;
        if (t.IsGenericType)
        {
            string name = (t.Namespace is null ? "" : t.Namespace + ".") + t.Name.Split('`')[0];
            return name + "<" + string.Join(",", t.GetGenericArguments().Select(TypeName)) + ">";
        }
        return (t.Namespace is null ? "" : t.Namespace + ".") + t.Name;
    }
    private static IEnumerable<string> Attributes(MemberInfo m) => m.GetCustomAttributesData()
        .Where(a => a.AttributeType.IsPublic || a.AttributeType.IsNestedPublic)
        .Select(a => TypeName(a.AttributeType) + (a.ConstructorArguments.Count == 0 ? "" : "(" + string.Join(",", a.ConstructorArguments.Select(x => x.Value?.ToString() ?? "null")) + ")"))
        .OrderBy(x => x, StringComparer.Ordinal);
}
