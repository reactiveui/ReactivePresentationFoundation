using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
private const string Owner = "System.Windows.Controls.Control";
private const string ContentOwner = "System.Windows.Controls.ItemsControl";
private static int Main(string[] args)
{
if (args.Length != 3 || args.Take(2).Any(p => p.Contains("microsoft.windowsdesktop.app.ref", StringComparison.Ordinal)))
    throw new ArgumentException("Supply own before/after PF implementations and the pinned public reference PF metadata.");
using var before = AssemblyDefinition.ReadAssembly(args[0]);
using var after = AssemblyDefinition.ReadAssembly(args[1]);
using var reference = AssemblyDefinition.ReadAssembly(args[2]);
if (before.Name.Name != "PresentationFramework" || after.Name.Name != "PresentationFramework" ||
    before.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") ||
    after.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") ||
    !reference.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute"))
    throw new InvalidDataException("Own implementation pair and genuine public reference metadata are required.");
var oldTypes = before.MainModule.GetTypes().ToDictionary(t => t.FullName);
var newTypes = after.MainModule.GetTypes().ToDictionary(t => Normalize(t.FullName));
var differences = new List<string>();
var changedBodies = new List<object>();
var counts = new Dictionary<string, int> { ["types"] = 0, ["methods"] = 0, ["bodies"] = 0, ["fields"] = 0, ["properties"] = 0, ["events"] = 0 };
void Check(bool value, string message) { if (!value) differences.Add(message); }
bool Equal(object? first, object? second) => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
Check(oldTypes.Keys.Order().SequenceEqual(newTypes.Keys.Order()), "type inventory");
foreach (var pair in oldTypes)
{
    if (!newTypes.TryGetValue(pair.Key, out var current)) { differences.Add(pair.Key + ":missing"); continue; }
    var original = pair.Value;
    counts["types"]++;
    Check(Equal(TypeShape(original), TypeShape(current)), pair.Key + ":type metadata");
    Check(Equal(original.Fields.Select(FieldShape), current.Fields.Select(FieldShape)), pair.Key + ":fields");
    Check(Equal(original.Properties.Select(PropertyShape), current.Properties.Select(PropertyShape)), pair.Key + ":properties");
    Check(Equal(original.Events.Select(EventShape), current.Events.Select(EventShape)), pair.Key + ":events");
    counts["fields"] += original.Fields.Count; counts["properties"] += original.Properties.Count; counts["events"] += original.Events.Count;
    foreach (var method in original.Methods)
    {
        var match = current.Methods.SingleOrDefault(m => Normalize(m.FullName) == method.FullName);
        Check(match is not null, method.FullName + ":missing");
        if (match is null) continue;
        Check(Equal(MethodShape(method), MethodShape(match)), method.FullName + ":method metadata");
        counts["methods"]++;
        if (method.HasBody)
        {
            counts["bodies"]++;
            var same = Equal(Body(method.Body), Body(match.Body));
            if (pair.Key == ContentOwner && method.Name is "MeasureCore" or "ArrangeCore")
            {
                Check(!same, method.FullName + ":expected changed bridge body");
                changedBodies.Add(new { method = method.FullName, before = Body(method.Body), after = Body(match.Body) });
            }
            else Check(same, method.FullName + ":body");
        }
    }
    var additions = current.Methods.Where(m => !original.Methods.Any(old => old.FullName == Normalize(m.FullName))).Select(m => m.Name).Order().ToArray();
    Check(additions.SequenceEqual(pair.Key == ContentOwner ? ["ArrangeControlContent", "MeasureControlContent"] : Array.Empty<string>()), pair.Key + ":method additions");
}
var ownerBefore = oldTypes[Owner];
var ownerAfter = newTypes[Owner];
var publicReferenceOwner = reference.MainModule.GetType(Owner);
var selected = new[] { "MeasureOverride", "ArrangeOverride" };
var canonical = selected.Select(name =>
{
    var expected = publicReferenceOwner.Methods.Single(m => m.Name == name);
    var actual = ownerAfter.Methods.Single(m => m.Name == name);
    Check(Equal(MethodShape(expected), MethodShape(actual)), name + ":exact public reference method metadata");
    Check(actual.IsFamily && actual.IsVirtual && !actual.IsFinal && !actual.IsNewSlot, name + ":protected open reuse-slot");
    return new { name, expected = MethodShape(expected), actual = MethodShape(actual), actualBody = Body(actual.Body) };
}).ToArray();
Check(ownerBefore.Fields.Count == ownerAfter.Fields.Count, "Control field count");
Check(reference.Name.FullName == after.Name.FullName, "canonical PF assembly version/public-key-token identity");
Check(!ownerAfter.IsSealed && !ownerAfter.IsAbstract && ownerAfter.IsPublic, "Control stays public/open/concrete");
foreach (var typeName in new[] { ContentOwner, "System.Windows.Controls.ContentControl", "System.Windows.Controls.UserControl" })
{
    Check(!newTypes[typeName].Methods.Any(m => selected.Contains(m.Name)), typeName + ":canonical overrides remain inherited");
}
var internalHooks = new[] { Owner, ContentOwner }.SelectMany(typeName => newTypes[typeName].Methods
    .Where(m => m.Name is "MeasureControlContent" or "ArrangeControlContent")
    .Select(m => { Check(m.IsAssembly && m.IsVirtual && !m.IsFinal && m.IsNewSlot == (typeName == Owner), m.FullName + ":internal open slot shape"); return MethodShape(m); })).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new
{
    passed = differences.Count == 0, before = Hash(args[0]), after = Hash(args[1]), reference = Hash(args[2]),
    scope = "Every own PF type/method/field/property/event is compared under the explicit declaration, defaults and custom-attribute projection; all executable symbolic IL, locals and exception regions are compared. Exactly two ItemsControl legacy Core bodies change and two internal ItemsControl overrides are added. All existing Control bodies and public/protected declarations remain unchanged. Public Microsoft reference declarations only; no Microsoft bodies read. Assembly attributes/MVID/PDB/version-transport metadata are outside this comparison.",
    counts, changedBodies, canonical, internalHooks, differences,
    assemblyIdentity = new { expected = reference.Name.FullName, actual = after.Name.FullName },
    ownerFieldsBefore = ownerBefore.Fields.Select(FieldShape), ownerFieldsAfter = ownerAfter.Fields.Select(FieldShape),
    itemsFieldsBefore = oldTypes[ContentOwner].Fields.Select(FieldShape), itemsFieldsAfter = newTypes[ContentOwner].Fields.Select(FieldShape),
    nestedTypesBefore = oldTypes.Values.Where(t => t.FullName.StartsWith(ContentOwner + "/", StringComparison.Ordinal)).Select(t => new
    {
        type = TypeShape(t), fields = t.Fields.Select(FieldShape), methods = t.Methods.Select(m => new { shape = MethodShape(m), body = m.HasBody ? Body(m.Body) : null }),
    }),
    nestedTypesAfter = newTypes.Values.Where(t => t.FullName.StartsWith(ContentOwner + "/", StringComparison.Ordinal)).Select(t => new
    {
        type = TypeShape(t), fields = t.Fields.Select(FieldShape), methods = t.Methods.Select(m => new { shape = MethodShape(m), body = m.HasBody ? Body(m.Body) : null }),
    }),
    compilerSymbols = CompilerSymbols.Pairs.Select(p => new { after = p.Key, before = p.Value }),
}, new JsonSerializerOptions { WriteIndented = true }));
return differences.Count == 0 ? 0 : 1;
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
    // Two inserted ItemsControl methods shift the unchanged preparation lambda's
    // generated declaring-type ordinal. This sole exact pair is reported in JSON;
    // every member shape, field, symbolic instruction, local and EH is still checked.
    internal static readonly KeyValuePair<string, string>[] Pairs =
    [
        new("System.Windows.Controls.ItemsControl/<>c__DisplayClass42_0", "System.Windows.Controls.ItemsControl/<>c__DisplayClass40_0"),
    ];
}

}
