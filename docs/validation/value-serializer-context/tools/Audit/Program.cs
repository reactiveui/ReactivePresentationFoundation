using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 2 || args.Any(path => path.Contains("microsoft.windowsdesktop.app.ref", StringComparison.Ordinal)))
            throw new ArgumentException("Supply two own RPF System.Xaml IMPLEMENTATIONS only; no Microsoft body access.");
        using var before = AssemblyDefinition.ReadAssembly(args[0]);
        using var after = AssemblyDefinition.ReadAssembly(args[1]);
        if (before.Name.Name != "System.Xaml" || after.Name.Name != "System.Xaml" ||
            new[] { before, after }.Any(assembly => assembly.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "ReferenceAssemblyAttribute")))
            throw new InvalidDataException("Own implementation pair required.");
        var oldTypes = before.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var newTypes = after.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var differences = new List<string>();
        var changedBodies = new List<string>();
        var counts = new Dictionary<string,int> { ["types"]=0,["methods"]=0,["bodies"]=0,["fields"]=0,["properties"]=0,["events"]=0 };
        var admittedBodies = new[] {
            "System.Windows.Markup.ValueSerializer System.Windows.Markup.ValueSerializerRuntime::GetSerializerFor(System.ComponentModel.PropertyDescriptor,System.Windows.Markup.IValueSerializerContext)",
            "System.Windows.Markup.ValueSerializer System.Windows.Markup.ValueSerializerRuntime::GetSerializerFor(System.Type,System.Windows.Markup.IValueSerializerContext)" };
        void Check(bool test, string detail) { if (!test) differences.Add(detail); }
        static bool Equal(object first, object second) => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
        Check(oldTypes.Keys.Order(StringComparer.Ordinal).SequenceEqual(newTypes.Keys.Order(StringComparer.Ordinal)), "exact type set");
        foreach (var pair in oldTypes)
        {
            if (!newTypes.TryGetValue(pair.Key, out var candidate)) { differences.Add("missing:"+pair.Key); continue; }
            var original = pair.Value;
            counts["types"]++;
            counts["fields"] += original.Fields.Count;
            counts["properties"] += original.Properties.Count;
            counts["events"] += original.Events.Count;
            Check(Equal(TypeShape(original), TypeShape(candidate)), pair.Key+":raw type metadata");
            Check(Equal(original.Fields.Select(FieldShape), candidate.Fields.Select(FieldShape)), pair.Key+":raw fields");
            Check(Equal(original.Properties.Select(PropertyShape), candidate.Properties.Select(PropertyShape)), pair.Key+":raw properties");
            Check(Equal(original.Events.Select(EventShape), candidate.Events.Select(EventShape)), pair.Key+":raw events");
            Check(original.Methods.Count == candidate.Methods.Count, pair.Key+":method count");
            foreach (var method in original.Methods)
            {
                var target = candidate.Methods.SingleOrDefault(item => item.FullName == method.FullName);
                if (target is null) { differences.Add("missing:"+method.FullName); continue; }
                counts["methods"]++;
                Check(Equal(MethodShape(method), MethodShape(target)), method.FullName+":raw method/parameter/default/NRT metadata");
                Check(method.HasBody == target.HasBody, method.FullName+":body presence");
                if (!method.HasBody || !target.HasBody) continue;
                counts["bodies"]++;
                if (Equal(Body(method.Body), Body(target.Body))) continue;
                changedBodies.Add(method.FullName);
                Check(admittedBodies.Contains(method.FullName, StringComparer.Ordinal), method.FullName+":unapproved body change");
            }
        }
        Check(changedBodies.Order(StringComparer.Ordinal).SequenceEqual(admittedBodies.Order(StringComparer.Ordinal)), "exact two context-bearing internal factory bodies");
        Check(before.Name.FullName == after.Name.FullName,"assembly identity");
        Console.WriteLine(JsonSerializer.Serialize(new { passed=differences.Count==0,before=Hash(args[0]),after=Hash(args[1]),counts,changedBodies,differences,
            scope="All own SX types/methods/properties/events/fields and raw attributes/NRT/defaults/flags equal; exactly two context-bearing internal ValueSerializerRuntime.GetSerializerFor bodies changed. All other own symbolic IL/locals/regions equal. No Microsoft bodies read; no nullable/attribute normalization. Assembly/MVID/PDB transport excluded." },new JsonSerializerOptions{WriteIndented=true}));
        return differences.Count==0?0:1;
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
