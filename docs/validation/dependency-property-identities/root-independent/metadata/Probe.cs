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
class Probe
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
    static object Row(MethodInfo m) {
        var n = new NullabilityInfoContext();
        return new { m.Name, Flags = m.Attributes.ToString(), ImplementationFlags = m.GetMethodImplementationFlags().ToString(),
            GenericArity = m.GetGenericArguments().Length,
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
        if (args.Length != 5) throw new ArgumentException("WPF framework current-products sealing-products output.json");
        using var rc = Context(args[0], args[1]);
        using var cc = Context(args[2], args[1]);
        using var bc = Context(args[3], args[1]);
        var rp = Path.Combine(args[0], "WindowsBase.dll");
        var cp = Path.Combine(args[2], "RPF.WindowsBase.dll");
        var bp = Path.Combine(args[3], "RPF.WindowsBase.dll");
        var rt = rc.LoadFromAssemblyPath(rp).GetType("System.Windows.DependencyProperty", true);
        var ct = cc.LoadFromAssemblyPath(cp).GetType("System.Windows.DependencyProperty", true);
        var bt = bc.LoadFromAssemblyPath(bp).GetType("System.Windows.DependencyProperty", true);
        MethodInfo Find(Type t, string name) => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single(m => m.Name == name);
        var rows = Names.Select(name => {
            var reference = Row(Find(rt, name)); var candidate = Row(Find(ct, name));
            return new { Name = name, Reference = reference, Candidate = candidate,
                Matches = JsonSerializer.Serialize(reference) == JsonSerializer.Serialize(candidate),
                Scope = name == "IsValidValue" ? "Existing NRT differs from genuine by established baseline; must remain unchanged" : "New declaration must match genuine" };
        }).ToArray();
        object Property(Type t) { var p = t.GetProperty("GlobalIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            return new { p.Name, Type = p.PropertyType.FullName, Flags = p.Attributes.ToString(),
                NonCompilerAttributes = Attributes(p.GetCustomAttributesData()), Getter = p.GetMethod.Attributes.ToString(), Setter = p.SetMethod?.Attributes.ToString() }; }
        var referenceProperty = Property(rt); var candidateProperty = Property(ct);
        var baseline = Row(Find(bt, "IsValidValue")); var current = Row(Find(ct, "IsValidValue"));
        bool baselineMatches = JsonSerializer.Serialize(baseline) == JsonSerializer.Serialize(current);
        bool propertyMatches = JsonSerializer.Serialize(referenceProperty) == JsonSerializer.Serialize(candidateProperty);
        var output = new { Scope = "Selected public declaration metadata, nullability and noncompiler attributes only; no target execution loading, method bodies, full API or platform certification",
            Inputs = new { Reference = Guard(rp), Candidate = Guard(cp), SealingBaseline = Guard(bp) },
            Rows = rows, GlobalIndexProperty = new { Reference = referenceProperty, Candidate = candidateProperty, Matches = propertyMatches },
            IsValidValueBaseline = new { Baseline = baseline, Current = current, Matches = baselineMatches },
            Passed = rows.Where(r => r.Name != "IsValidValue").All(r => r.Matches) && baselineMatches && propertyMatches };
        File.WriteAllText(args[4], JsonSerializer.Serialize(output, Json) + "\n");
        Console.WriteLine(JsonSerializer.Serialize(new { output.Passed, NewMethodRows = 4, GlobalIndexPropertyMatches = propertyMatches, IsValidValueBaselineUnchanged = baselineMatches }));
        if (!output.Passed) Environment.ExitCode = 1;
    }
}
