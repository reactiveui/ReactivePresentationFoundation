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
class DelegateProbe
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
        p.Name, Type = p.ParameterType.FullName, Flags = p.Attributes.ToString(), Nullability = Tree(n.Create(p)),
        NonCompilerAttributes = Attributes(p.GetCustomAttributesData()) };
    static object Row(MethodBase m) {
        var n = new NullabilityInfoContext();
        return new { m.Name, Flags = m.Attributes.ToString(), ImplementationFlags = m.GetMethodImplementationFlags().ToString(),
            NonCompilerAttributes = Attributes(m.GetCustomAttributesData()),
            Return = m is MethodInfo mi ? Parameter(n, mi.ReturnParameter) : null,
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
        if (args.Length != 4) throw new ArgumentException("WPF framework candidate-products output.json");
        using var rc = Context(args[0], args[1]);
        using var cc = Context(args[2], args[1]);
        var rp = Path.Combine(args[0], "WindowsBase.dll");
        var cp = Path.Combine(args[2], "RPF.WindowsBase.dll");
        var rt = rc.LoadFromAssemblyPath(rp).GetType("System.Windows.ValidateValueCallback", true);
        var ct = cc.LoadFromAssemblyPath(cp).GetType("System.Windows.ValidateValueCallback", true);
        MethodBase Find(Type t, string name) => name == ".ctor" ? t.GetConstructors().Single() :
            t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single(m => m.Name == name);
        var rows = new[] { ".ctor", "Invoke", "BeginInvoke", "EndInvoke" }.Select(name => {
            var reference = Row(Find(rt, name)); var candidate = Row(Find(ct, name));
            return new { Name = name, Reference = reference, Candidate = candidate,
                Matches = JsonSerializer.Serialize(reference) == JsonSerializer.Serialize(candidate) };
        }).ToArray();
        object TypeRow(Type t) => new { Name = t.FullName, Flags = t.Attributes.ToString(), Base = t.BaseType.FullName,
            NonCompilerAttributes = Attributes(t.GetCustomAttributesData()) };
        var referenceType = TypeRow(rt); var candidateType = TypeRow(ct);
        bool typeMatches = JsonSerializer.Serialize(referenceType) == JsonSerializer.Serialize(candidateType);
        var output = new { Scope = "Delegate public declaration metadata, nullability and noncompiler attributes only; no target execution loading or method bodies",
            Inputs = new { Reference = Guard(rp), Candidate = Guard(cp) }, Rows = rows,
            Type = new { Reference = referenceType, Candidate = candidateType, Matches = typeMatches },
            Passed = rows.All(r => r.Matches) && typeMatches };
        File.WriteAllText(args[3], JsonSerializer.Serialize(output, Json) + "\n");
        Console.WriteLine(JsonSerializer.Serialize(new { output.Passed, Rows = rows.Select(r => new { r.Name, r.Matches }), TypeMatches = typeMatches }));
        if (!output.Passed) Environment.ExitCode = 1;
    }
}
