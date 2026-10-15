// Public declaration metadata only. Requires System.Reflection.MetadataLoadContext.
// Args: WPF reference directory, framework reference directory, current products,
// sealing-baseline products, output JSON. Target assemblies are never execution-loaded.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Collections.Generic;
class DispatcherProbe
{
    static readonly string[] Names = { "get_GlobalIndex", "IsValidType", "GetHashCode", "ToString", "IsValidValue" };
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static bool CompilerAttribute(CustomAttributeData a) => a.AttributeType.FullName is
        "System.Runtime.CompilerServices.NullableAttribute" or
        "System.Runtime.CompilerServices.NullableContextAttribute" or
        "System.Runtime.CompilerServices.CompilerGeneratedAttribute" or
        "System.Runtime.CompilerServices.RefSafetyRulesAttribute";
    static object Value(CustomAttributeTypedArgument a) => new {
        Type = a.ArgumentType.FullName,
        Value = a.Value is IEnumerable<CustomAttributeTypedArgument> values ?
            (object)values.Select(Value).ToArray() : a.Value?.ToString()
    };
    static object[] Attributes(IEnumerable<CustomAttributeData> attrs) => attrs.Where(a => !CompilerAttribute(a))
        .Select(a => (object)new { Type = a.AttributeType.FullName,
            ConstructorArguments = a.ConstructorArguments.Select(Value).ToArray(),
            NamedArguments = a.NamedArguments.Select(n => new { n.MemberName, Value = Value(n.TypedValue) }).ToArray() }).ToArray();
    static object Tree(NullabilityInfo n) => new { Read = n.ReadState.ToString(), Write = n.WriteState.ToString(),
        Element = n.ElementType == null ? null : Tree(n.ElementType), Arguments = n.GenericTypeArguments.Select(Tree).ToArray() };
    static object Parameter(NullabilityInfoContext n, ParameterInfo p) => new {
        p.Name, Type = p.ParameterType.ToString(), Flags = p.Attributes.ToString(), Nullability = Tree(n.Create(p)),
        NonCompilerAttributes = Attributes(p.GetCustomAttributesData()) };
    static object Row(MethodInfo m) {
        var n = new NullabilityInfoContext();
        return new { m.Name, Flags = m.Attributes.ToString(), ImplementationFlags = m.GetMethodImplementationFlags().ToString(),
            GenericParameters = m.GetGenericArguments().Select(g => new { g.Name, Flags = g.GenericParameterAttributes.ToString(), Constraints = g.GetGenericParameterConstraints().Select(t => t.ToString()).ToArray(), NonCompilerAttributes = Attributes(g.GetCustomAttributesData()) }).ToArray(),
            NonCompilerAttributes = Attributes(m.GetCustomAttributesData()), Return = Parameter(n, m.ReturnParameter),
            Parameters = m.GetParameters().Select(p => Parameter(n, p)).ToArray() };
    }
    static MetadataLoadContext Context(string primary, string framework) {
        var paths = Directory.GetFiles(primary, "*.dll").Concat(Directory.GetFiles(framework, "*.dll"))
            .GroupBy(p => AssemblyName.GetAssemblyName(p).Name, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        return new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    }
    static object Guard(string p) => new { Path = Path.GetFullPath(p), Bytes = new FileInfo(p).Length,
        Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant() };
    static void Main(string[] args) {
        if (args.Length != 4) throw new ArgumentException("WPF framework products output.json");
        using var rc = Context(args[0], args[1]); using var cc = Context(args[2], args[1]);
        var rp = Path.Combine(args[0], "WindowsBase.dll"); var cp = Path.Combine(args[2], "RPF.WindowsBase.dll");
        var ra = rc.LoadFromAssemblyPath(rp); var ca = cc.LoadFromAssemblyPath(cp);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        string Key(MemberInfo m) => m.MemberType + ":" + m.Name + (m is MethodInfo mi ? ":" + string.Join(",", mi.GetParameters().Select(p => p.ParameterType.ToString())) : "");
        object Shape(MemberInfo m) {
            if (m is MethodInfo mi) return Row(mi);
            if (m is FieldInfo fi) return new { fi.Name, Type = fi.FieldType.ToString(), Flags = fi.Attributes.ToString(), Constant = fi.IsLiteral ? fi.GetRawConstantValue()?.ToString() : null, NonCompilerAttributes = Attributes(fi.GetCustomAttributesData()) };
            var pi = (PropertyInfo)m; return new { pi.Name, Type = pi.PropertyType.ToString(), Flags = pi.Attributes.ToString(), GetterFlags = pi.GetMethod?.Attributes.ToString(), SetterFlags = pi.SetMethod?.Attributes.ToString(), NonCompilerAttributes = Attributes(pi.GetCustomAttributesData()) };
        }
        bool Selected(string type, MemberInfo m) {
            if (m is MethodInfo method && !(method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly)) return false;
            if (type.EndsWith(".Dispatcher")) return m is MethodInfo mm && mm.Name == "InvokeAsync" && mm.IsGenericMethod;
            if (type.EndsWith(".DispatcherOperation")) return new[] { "Dispatcher", "get_Dispatcher", "InvokeDelegateCore", "Wait", "GetAwaiter" }.Contains(m.Name) && m is MethodInfo or PropertyInfo;
            if (type.EndsWith("Status")) return m is FieldInfo f && f.IsPublic;
            return m is MethodInfo or PropertyInfo;
        }
        var rows = new List<object>(); bool passed = true;
        foreach (var name in new[] { "System.Windows.Threading.Dispatcher", "System.Windows.Threading.DispatcherOperation", "System.Windows.Threading.DispatcherOperationStatus", "System.Windows.Threading.DispatcherOperation`1" }) {
            var rt = ra.GetType(name, true); var ct = ca.GetType(name, true);
            var refs = rt.GetMembers(flags).Where(m => Selected(name,m)).OrderBy(Key).ToArray();
            var candidates = ct.GetMembers(flags).Where(m => Selected(name,m)).ToDictionary(Key);
            foreach (var m in refs) {
                var reference = Shape(m); var candidate = candidates.TryGetValue(Key(m), out var cm) ? Shape(cm) : null;
                bool matches = JsonSerializer.Serialize(reference) == JsonSerializer.Serialize(candidate); passed &= matches;
                rows.Add(new { Type = name, Member = Key(m), Reference = reference, Candidate = candidate, Matches = matches });
            }
            if (name.EndsWith("`1")) {
                object TypeShape(Type t) => new { t.IsSealed, t.IsAbstract, Base = t.BaseType.ToString(), PublicProtectedConstructors = t.GetConstructors(flags).Count(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly), NonCompilerAttributes = Attributes(t.GetCustomAttributesData()), GenericParameters = t.GetGenericArguments().Select(g => new { g.Name, Flags = g.GenericParameterAttributes.ToString(), Constraints = g.GetGenericParameterConstraints().Select(c => c.ToString()).ToArray() }).ToArray() };
                var reference = TypeShape(rt); var candidate = TypeShape(ct); bool matches = JsonSerializer.Serialize(reference) == JsonSerializer.Serialize(candidate);passed &= matches;
                rows.Add(new { Type = name, Member = "generic-type-shape", Reference = reference, Candidate = candidate, Matches = matches });
            }
        }
        File.WriteAllText(args[3], JsonSerializer.Serialize(new { Scope = "Selected genuine declaration/NRT/noncompiler-attribute comparison, including canonical19 rows plus existing base awaiter and generic shape; no target execution or method bodies", Reference = Guard(rp), Candidate = Guard(cp), Rows = rows, Passed = passed }, Json) + "\n");
        Console.WriteLine(JsonSerializer.Serialize(new { Passed = passed, Rows = rows.Count })); if (!passed) Environment.ExitCode = 1;
    }
}
