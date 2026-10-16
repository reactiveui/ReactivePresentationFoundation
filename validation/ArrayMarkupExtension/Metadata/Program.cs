using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Program
{
    private static readonly string[] AddedTypes =
    [
        "System.Windows.Markup.ArrayExtension",
    ];

    private static int Main(string[] args)
    {
        if (args is ["self-test"]) return AugmentationSelfTest();
        if (args.Length == 4 && args[0] == "suite") return Suite(args[1..]);
        if (args.Length != 3 || args.Take(2).Any(path => path.Contains("microsoft.windowsdesktop.app.ref", StringComparison.Ordinal)))
            throw new ArgumentException("Supply own before/after System.Xaml and pinned public reference metadata.");
        using var before = AssemblyDefinition.ReadAssembly(args[0]);
        using var after = AssemblyDefinition.ReadAssembly(args[1]);
        using var reference = AssemblyDefinition.ReadAssembly(args[2]);
        if (before.Name.Name != "System.Xaml" || after.Name.Name != "System.Xaml" ||
            before.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            after.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            !reference.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "ReferenceAssemblyAttribute"))
            throw new InvalidDataException("Own implementations and public reference metadata required.");
        var oldTypes = before.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var newTypes = after.MainModule.GetTypes().ToDictionary(type => type.FullName);
        var differences = new List<string>();
        var counts = new Dictionary<string, int> { ["types"] = 0, ["methods"] = 0, ["bodies"] = 0, ["fields"] = 0, ["properties"] = 0, ["events"] = 0 };
        void Check(bool condition, string message) { if (!condition) differences.Add(message); }
        bool Equal(object? first, object? second) => JsonSerializer.Serialize(first) == JsonSerializer.Serialize(second);
        var additions = newTypes.Keys.Except(oldTypes.Keys).Order(StringComparer.Ordinal).ToArray();
        Check(additions.SequenceEqual(AddedTypes.Where(name => !oldTypes.ContainsKey(name)).Order(StringComparer.Ordinal)), "exact admitted added types");
        Check(oldTypes.Keys.All(newTypes.ContainsKey), "no removed type");
        foreach (var (name, original) in oldTypes)
        {
            if (!newTypes.TryGetValue(name, out var candidate)) { differences.Add(name + ":missing"); continue; }
            counts["types"]++;
            counts["fields"] += original.Fields.Count;
            counts["properties"] += original.Properties.Count;
            counts["events"] += original.Events.Count;
            Check(Equal(TypeShape(original), TypeShape(candidate)), name + ":type metadata except exact separately verified runtime augmentations");
            Check(Equal(original.Fields.Select(FieldShape), candidate.Fields.Select(FieldShape)), name + ":fields/raw attributes");
            Check(Equal(original.Properties.Select(PropertyShape), candidate.Properties.Select(PropertyShape)), name + ":properties");
            Check(Equal(original.Events.Select(EventShape), candidate.Events.Select(EventShape)), name + ":events");
            Check(original.Methods.Count == candidate.Methods.Count, name + ":method count");
            foreach (var method in original.Methods)
            {
                var target = candidate.Methods.SingleOrDefault(value => value.FullName == method.FullName);
                if (target is null) { differences.Add(method.FullName + ":missing"); continue; }
                counts["methods"]++;
                Check(Equal(MethodShape(method), MethodShape(target)), method.FullName + ":method metadata");
                Check(method.HasBody == target.HasBody, method.FullName + ":body presence");
                if (!method.HasBody) continue;
                counts["bodies"]++;
                Check(Equal(Body(method.Body), Body(target.Body)), method.FullName + ":symbolic body/locals/exception regions");
            }
        }
        var canonical = AddedTypes.Select(name =>
        {
            var actual = newTypes[name];
            var expected = reference.MainModule.GetType(name);
            var rawReferenceClassAttributesEqual = Equal(Attrs(expected.CustomAttributes), Attrs(actual.CustomAttributes));
            var referenceDeclaredShapeEqual = Equal(TypeShape(expected), TypeShape(actual, omitVerifiedRuntimeAugmentations: true))
                && Equal(expected.Methods.OrderBy(method => method.Name, StringComparer.Ordinal).Select(MethodShape), actual.Methods.Where(method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly).OrderBy(method => method.Name, StringComparer.Ordinal).Select(MethodShape))
                && Equal(expected.Properties.OrderBy(property => property.Name, StringComparer.Ordinal).Select(PropertyShape), actual.Properties.OrderBy(property => property.Name, StringComparer.Ordinal).Select(PropertyShape));
            Check(referenceDeclaredShapeEqual, name + ":exact reference-declared shape with separately verified runtime augmentations");
            Check(!rawReferenceClassAttributesEqual, name + ":raw whole-reference class attributes intentionally differ");
            Check(actual.Fields.Count == 2 && actual.Fields.All(field => field.IsPrivate && !field.IsStatic) && actual.Fields.Single(field => field.Name == "_type").FieldType.FullName == "System.Type" && actual.Fields.Single(field => field.Name == "_items").FieldType.FullName == "System.Collections.ArrayList", name + ":exact two private instance references");
            return new { name, rawReferenceClassAttributesEqual, referenceDeclaredShapeEqual, type = TypeShape(actual), fields = actual.Fields.Select(FieldShape), methods = actual.Methods.Select(MethodShape), properties = actual.Properties.Select(PropertyShape) };
        }).ToArray();
        var runtimeAugmentations = AddedTypes.Select(name =>
        {
            var type = newTypes[name];
            var approved = type.CustomAttributes.Where(attribute => IsVerifiedRuntimeAugmentation(attribute, name)).ToArray();
            Check(approved.Length == 1, name + ":exact runtime augmentation count/values");
            return new { name, attributes = approved.Select(TypedAttribute).ToArray() };
        }).ToArray();
        Check(before.Name.FullName == after.Name.FullName && reference.Name.FullName == after.Name.FullName, "canonical assembly identity");
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            passed = differences.Count == 0,
            before = Hash(args[0]), after = Hash(args[1]), reference = Hash(args[2]), counts, additions, canonical, runtimeAugmentations,
            differences,
            scope = "All preexisting own SX member/field/property/event metadata and symbolic IL/locals/exception regions unchanged. Class attributes differ only by one exact ArrayExtension runtime forwarding history augmentation, verified separately from the public reference facade. No nullable normalization. Reference declaration order ignored by matching method/property names. Whole-reference class attribute equality intentionally false. Assembly attrs/MVID/PDB/version transport excluded. No Microsoft bodies read.",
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
            var values = counters.Attributes().ToDictionary(attribute => attribute.Name.LocalName, attribute => int.Parse(attribute.Value, CultureInfo.InvariantCulture));
            var total = values["total"];
            var valid = values["executed"] == total && values["passed"] == total && total == results.Length
                && values.Where(pair => pair.Key is not ("total" or "executed" or "passed" or "completed")).All(pair => pair.Value == 0)
                && (!values.TryGetValue("completed", out var completed) || completed == 0 || completed == total)
                && results.All(value => (string?)value.Attribute("outcome") == "Passed");
            return new { path, sha256 = Hash(path), total, counters = values, resultRows = results.Length, valid };
        }).ToArray();
        var passed = rows.All(row => row.valid);
        Console.WriteLine(JsonSerializer.Serialize(new { passed, total = rows.Sum(row => row.total), rows }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static string[] Attrs(IEnumerable<CustomAttribute> attrs) => attrs.Select(a => a.AttributeType.FullName + ":" + Convert.ToHexStringLower(a.GetBlob())).ToArray();
static object TypeShape(TypeDefinition t, bool omitVerifiedRuntimeAugmentations = false) => new { Name = Normalize(t.FullName), Flags = t.Attributes.ToString(), Base = t.BaseType?.FullName, Attrs = Attrs(t.CustomAttributes.Where(attribute => !omitVerifiedRuntimeAugmentations || !IsVerifiedRuntimeAugmentation(attribute, t.FullName))), Interfaces = t.Interfaces.Select(i => i.InterfaceType.FullName), Generics = t.GenericParameters.Select(Generic) };
static bool IsVerifiedRuntimeAugmentation(CustomAttribute attribute, string owner)
{
    if (attribute.Fields.Count != 0 || attribute.Properties.Count != 0 || attribute.ConstructorArguments.Count != 1) return false;
    if (attribute.Constructor.Name != ".ctor" || !attribute.Constructor.HasThis || attribute.Constructor.ReturnType.FullName != "System.Void"
        || attribute.Constructor.Parameters.Count != 1) return false;
    if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.TypeForwardedFromAttribute")
    {
        var expected = owner switch
        {
            "System.Windows.Markup.ArrayExtension" => "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35",
            _ => null,
        };
        return expected is not null && attribute.Constructor.Parameters[0].ParameterType.FullName == "System.String" && attribute.ConstructorArguments[0].Type.FullName == "System.String"
            && attribute.ConstructorArguments[0].Value is string text && text == expected;
    }
    return false;
}
static int AugmentationSelfTest()
{
    using var module = ModuleDefinition.CreateModule("System.Xaml.dll", ModuleKind.Dll);
    const string owner = "System.Windows.Markup.ArrayExtension";
    var attributeType = new TypeReference("System.Runtime.CompilerServices", "TypeForwardedFromAttribute", module, module.TypeSystem.CoreLibrary);
    var constructor = new MethodReference(".ctor", module.TypeSystem.Void, attributeType) { HasThis = true };
    constructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
    var attribute = new CustomAttribute(constructor);
    var expected = "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    attribute.ConstructorArguments.Add(new CustomAttributeArgument(module.TypeSystem.String, expected));
    var rows = new List<object>();
    void Test(string name, bool passed) { rows.Add(new { name, passed }); if (!passed) throw new InvalidDataException(name); }
    Test("exact-known-runtime-attribute", IsVerifiedRuntimeAugmentation(attribute, owner));
    Test("wrong-owner-rejected", !IsVerifiedRuntimeAugmentation(attribute, "System.Windows.Markup.Other"));
    attribute.ConstructorArguments[0] = new CustomAttributeArgument(module.TypeSystem.String, expected + ".wrong");
    Test("wrong-identity-rejected", !IsVerifiedRuntimeAugmentation(attribute, owner));
    attribute.ConstructorArguments[0] = new CustomAttributeArgument(module.TypeSystem.String, expected);
    attribute.Properties.Add(new CustomAttributeNamedArgument("Unexpected", new CustomAttributeArgument(module.TypeSystem.Boolean, true)));
    Test("extra-named-argument-rejected", !IsVerifiedRuntimeAugmentation(attribute, owner));
    attribute.Properties.Clear();
    constructor.Parameters[0].ParameterType = module.TypeSystem.Object;
    Test("wrong-constructor-signature-rejected", !IsVerifiedRuntimeAugmentation(attribute, owner));
    Console.WriteLine(JsonSerializer.Serialize(new { passed = true, rows }, new JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
static object TypedAttribute(CustomAttribute attribute) => new
{
    type = attribute.AttributeType.FullName,
    constructor = attribute.Constructor.FullName,
    arguments = attribute.ConstructorArguments.Select(argument => new { type = argument.Type.FullName, value = argument.Value is TypeReference type ? type.FullName : argument.Value }),
    raw = Convert.ToHexStringLower(attribute.GetBlob()),
};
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
