using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
    private static readonly string[] Selected = ["FindName", "RegisterName", "UnregisterName"];
    private static int Main(string[] args)
    {
        if (args.Length == 4 && args[0] == "suite") return Suite(args[1..]);
        if (args.Length != 3 || args.Take(2).Any(path => path.Contains("microsoft.windowsdesktop.app.ref", StringComparison.Ordinal)))
            throw new ArgumentException("Own before/after PF and pinned public reference PF metadata required.");
        using var before = AssemblyDefinition.ReadAssembly(args[0]);
        using var after = AssemblyDefinition.ReadAssembly(args[1]);
        using var reference = AssemblyDefinition.ReadAssembly(args[2]);
        if (before.Name.Name != "PresentationFramework" || after.Name.Name != "PresentationFramework" ||
            before.CustomAttributes.Any(attr => attr.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            after.CustomAttributes.Any(attr => attr.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            !reference.CustomAttributes.Any(attr => attr.AttributeType.Name == "ReferenceAssemblyAttribute"))
            throw new InvalidDataException("Own implementations and genuine public-reference metadata only.");
        var oldTypes = before.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var newTypes = after.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var differences = new List<string>();
        var counts = new Dictionary<string, int> { ["types"] = 0, ["methods"] = 0, ["bodies"] = 0, ["fields"] = 0, ["properties"] = 0, ["events"] = 0 };
        void Check(bool condition, string message) { if (!condition) differences.Add(message); }
        bool Equal(object? first, object? second) => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
        Check(oldTypes.Keys.Order().SequenceEqual(newTypes.Keys.Order()), "type inventory");
        foreach (var (name, original) in oldTypes)
        {
            if (!newTypes.TryGetValue(name, out var candidate)) { differences.Add(name + ":missing"); continue; }
            counts["types"]++;
            counts["fields"] += original.Fields.Count;
            counts["properties"] += original.Properties.Count;
            counts["events"] += original.Events.Count;
            Check(Equal(TypeShape(original), TypeShape(candidate)), name + ":type metadata");
            Check(Equal(original.Fields.Select(FieldShape), candidate.Fields.Select(FieldShape)), name + ":fields/raw attributes");
            Check(Equal(original.Properties.Select(PropertyShape), candidate.Properties.Select(PropertyShape)), name + ":properties");
            Check(Equal(original.Events.Select(EventShape), candidate.Events.Select(EventShape)), name + ":events");
            Check(original.Methods.Count == candidate.Methods.Count, name + ":method count");
            foreach (var method in original.Methods)
            {
                var target = candidate.Methods.SingleOrDefault(value => value.FullName == method.FullName);
                if (target is null) { differences.Add(method.FullName + ":missing"); continue; }
                counts["methods"]++;
                Check(Equal(ScopedMethod(method), ScopedMethod(target)), method.FullName + ":method metadata");
                Check(method.HasBody == target.HasBody, method.FullName + ":body presence");
                if (method.HasBody)
                {
                    counts["bodies"]++;
                    Check(Equal(Body(method.Body), Body(target.Body)), method.FullName + ":symbolic body/locals/exception regions");
                }
            }
        }
        var canonical = Selected.Select(name =>
        {
            var oldMethod = oldTypes["System.Windows.FrameworkElement"].Methods.Single(method => method.Name == name);
            var method = newTypes["System.Windows.FrameworkElement"].Methods.Single(method => method.Name == name);
            var expected = reference.MainModule.GetType("System.Windows.FrameworkElement").Methods.Single(value => value.Name == name);
            var rawEqual = Equal(MethodShape(expected), MethodShape(method));
            Check(Equal(ScopedMethod(expected), ScopedMethod(method)), name + ":canonical non-NRT contract");
            Check(method.IsPublic && !method.IsVirtual && !method.IsStatic, name + ":public instance nonvirtual");
            return new { name, rawEncodingEqual = rawEqual, oldRaw = MethodShape(oldMethod), expectedRaw = MethodShape(expected), actualRaw = MethodShape(method), scopedEqual = Equal(ScopedMethod(expected), ScopedMethod(method)) };
        }).ToArray();
        Check(before.Name.FullName == after.Name.FullName && reference.Name.FullName == after.Name.FullName, "canonical assembly identity");
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            passed = differences.Count == 0, before = Hash(args[0]), after = Hash(args[1]), reference = Hash(args[2]), counts,
            scope = "All own PF type/member/field/property/event metadata and symbolic executable IL/locals/exception regions; only the three named FE method nullable encodings and FindName return carrier-row presence normalized. Recursive effective NRT is separately checked. Assembly attributes/MVID/PDB/build-version transport excluded. Public Microsoft declarations only; no Microsoft bodies read.",
            canonical, differences,
        }, new JsonSerializerOptions { WriteIndented = true }));
        return differences.Count == 0 ? 0 : 1;
    }

    private static int Suite(string[] paths)
    {
        var rows = paths.Select(path =>
        {
            var document = XDocument.Load(path);
            var counters = document.Descendants().Single(value => value.Name.LocalName == "Counters");
            var results = document.Descendants().Where(value => value.Name.LocalName == "UnitTestResult").ToArray();
            var total = int.Parse(counters.Attribute("total")!.Value, CultureInfo.InvariantCulture);
            var executed = int.Parse(counters.Attribute("executed")!.Value, CultureInfo.InvariantCulture);
            var passed = int.Parse(counters.Attribute("passed")!.Value, CultureInfo.InvariantCulture);
            var failed = int.Parse(counters.Attribute("failed")!.Value, CultureInfo.InvariantCulture);
            return new { path, sha256 = Hash(path), total, executed, passed, failed, resultRows = results.Length,
                allOutcomesPassed = results.All(value => (string?)value.Attribute("outcome") == "Passed"),
                countersAgree = total == executed && total == passed && failed == 0 && total == results.Length };
        }).ToArray();
        var success = rows.All(value => value.allOutcomesPassed && value.countersAgree) && rows.Sum(value => value.total) == 2233;
        Console.WriteLine(JsonSerializer.Serialize(new { passed = success, total = rows.Sum(value => value.total), rows }, new JsonSerializerOptions { WriteIndented = true }));
        return success ? 0 : 1;
    }

    private static JsonNode ScopedMethod(MethodDefinition method)
    {
        var node = JsonSerializer.SerializeToNode(MethodShape(method))!;
        if (method.DeclaringType.FullName != "System.Windows.FrameworkElement" || !Selected.Contains(method.Name)) return node;
        static void Filter(JsonNode owner, string key)
        {
            var values = owner[key]!.AsArray();
            for (var index = values.Count - 1; index >= 0; index--)
            {
                var value = values[index]!.GetValue<string>();
                if (value.StartsWith("System.Runtime.CompilerServices.NullableContextAttribute:", StringComparison.Ordinal) ||
                    value.StartsWith("System.Runtime.CompilerServices.NullableAttribute:", StringComparison.Ordinal)) values.RemoveAt(index);
            }
        }
        Filter(node, "Attrs");
        if (method.Name == "FindName") { Filter(node, "ReturnAttrs"); node["ReturnRowPresent"] = false; }
        foreach (var parameter in node["Parameters"]!.AsArray()) Filter(parameter!, "Attrs");
        return node;
    }
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static string[] Attrs(IEnumerable<CustomAttribute> attrs) => attrs.Select(a => a.AttributeType.FullName + ":" + Convert.ToHexStringLower(a.GetBlob())).ToArray();
static object TypeShape(TypeDefinition t) => new { Name = Normalize(t.FullName), Flags = t.Attributes.ToString(), Base = t.BaseType?.FullName, Attrs = Attrs(t.CustomAttributes), Interfaces = t.Interfaces.Select(i => i.InterfaceType.FullName), Generics = t.GenericParameters.Select(Generic) };
static object Generic(GenericParameter p) => new { p.Name, Flags = p.Attributes.ToString(), Constraints = p.Constraints.Select(c => c.ConstraintType.FullName), Attrs = Attrs(p.CustomAttributes) };
static object FieldShape(FieldDefinition f) => new { Name = Normalize(f.FullName), Type = f.FieldType.FullName, Flags = f.Attributes.ToString(), f.HasConstant, Constant = f.HasConstant ? Convert.ToString(f.Constant, CultureInfo.InvariantCulture) : null, Initial = Convert.ToHexStringLower(f.InitialValue), Attrs = Attrs(f.CustomAttributes) };
static object PropertyShape(PropertyDefinition p) => new { p.Name, Type = p.PropertyType.FullName, Flags = p.Attributes.ToString(), Getter = p.GetMethod?.FullName, Setter = p.SetMethod?.FullName, Attrs = Attrs(p.CustomAttributes), Parameters = p.Parameters.Select(Parameter) };
static object EventShape(EventDefinition e) => new { e.Name, Type = e.EventType.FullName, Flags = e.Attributes.ToString(), Add = e.AddMethod?.FullName, Remove = e.RemoveMethod?.FullName, Attrs = Attrs(e.CustomAttributes) };
static object Parameter(ParameterDefinition p) => new { p.Name, p.Index, RowPresent = p.MetadataToken.RID != 0, Type = p.ParameterType.FullName, ValueType = p.ParameterType.IsValueType, Flags = p.Attributes.ToString(), p.HasConstant, Constant = p.HasConstant ? Convert.ToString(p.Constant, CultureInfo.InvariantCulture) : null, Attrs = Attrs(p.CustomAttributes) };
static object MethodShape(MethodDefinition m) => new { Name = Normalize(m.FullName), Flags = m.Attributes.ToString(), CallingConvention = m.CallingConvention.ToString(), m.HasThis, m.ExplicitThis, Impl = m.ImplAttributes.ToString(), Attrs = Attrs(m.CustomAttributes), Returns = m.ReturnType.FullName, ReturnValueType = m.ReturnType.IsValueType, ReturnFlags = m.MethodReturnType.Attributes.ToString(), ReturnRowPresent = m.MethodReturnType.MetadataToken.RID != 0, ReturnHasConstant = m.MethodReturnType.HasConstant, ReturnAttrs = Attrs(m.MethodReturnType.CustomAttributes), ReturnConstant = m.MethodReturnType.HasConstant ? Convert.ToString(m.MethodReturnType.Constant, CultureInfo.InvariantCulture) : null, Parameters = m.Parameters.Select(Parameter), Generics = m.GenericParameters.Select(Generic) };
static object Body(MethodBody b) => new { b.InitLocals, b.MaxStackSize, Locals = b.Variables.Select(v => new { v.Index, Type = Normalize(v.VariableType.FullName) }), Instructions = b.Instructions.Select(i => new { i.Offset, Op = i.OpCode.Code.ToString(), Operand = Symbol(i.Operand) }), Exceptions = b.ExceptionHandlers.Select(e => new { Type = e.HandlerType.ToString(), Catch = e.CatchType?.FullName, TryStart = e.TryStart?.Offset, TryEnd = e.TryEnd?.Offset, HandlerStart = e.HandlerStart?.Offset, HandlerEnd = e.HandlerEnd?.Offset, FilterStart = e.FilterStart?.Offset }) };
static string Normalize(string value) { foreach (var pair in CompilerSymbols.Pairs) value = value.Replace(pair.Key, pair.Value, StringComparison.Ordinal); return value; }
static string? Symbol(object? value) => value switch { null => null, Instruction i => "offset:" + i.Offset, Instruction[] a => "offsets:" + string.Join(',', a.Select(i => i.Offset)), VariableDefinition v => "local:" + v.Index + ":" + Normalize(v.VariableType.FullName), ParameterDefinition p => "parameter:" + p.Index + ":" + p.ParameterType.FullName, MemberReference m => Normalize(m.FullName), CallSite c => c.ToString(), _ => Convert.ToString(value, CultureInfo.InvariantCulture) };
static class CompilerSymbols
{
    internal static readonly KeyValuePair<string, string>[] Pairs = [];
}

}
