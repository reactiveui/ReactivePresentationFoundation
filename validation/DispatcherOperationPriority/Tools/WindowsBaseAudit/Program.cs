using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mono.Cecil;
using Mono.Cecil.Cil;
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 3 || args.Take(2).Any(path => path.Contains("microsoft.windowsdesktop.app.ref", StringComparison.Ordinal)))
            throw new ArgumentException("Own before/after WB and genuine public reference required.");
        using var before = AssemblyDefinition.ReadAssembly(args[0]);
        using var after = AssemblyDefinition.ReadAssembly(args[1]);
        using var reference = AssemblyDefinition.ReadAssembly(args[2]);
        if (before.Name.Name != "RPF.WindowsBase" || after.Name.FullName != before.Name.FullName ||
            before.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            after.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") ||
            reference.Name.Name != "WindowsBase" || !reference.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute"))
            throw new InvalidDataException("Wrong own/reference identities.");
        var oldTypes = before.MainModule.GetTypes().ToDictionary(t => t.FullName);
        var newTypes = after.MainModule.GetTypes().ToDictionary(t => t.FullName);
        var framework = (string)after.CustomAttributes.Single(a => a.AttributeType.Name == "TargetFrameworkAttribute").ConstructorArguments[0].Value;
        if ((string)before.CustomAttributes.Single(a => a.AttributeType.Name == "TargetFrameworkAttribute").ConstructorArguments[0].Value != framework)
            throw new InvalidDataException("Cross-target own comparison is forbidden.");
        var changes = new List<Change>();
        var failures = new List<string>();
        var counts = new Dictionary<string, int> { ["types"] = 0, ["methods"] = 0, ["bodies"] = 0, ["fields"] = 0, ["properties"] = 0, ["events"] = 0 };
        bool Equal(object? a, object? b) => JsonSerializer.Serialize(a) == JsonSerializer.Serialize(b);
        void Difference(string category, string name, object? a, object? b)
        {
            if (!Equal(a, b)) changes.Add(new(category, name, a, b));
        }
        Difference("type inventory", "module", oldTypes.Keys.Order().ToArray(), newTypes.Keys.Order().ToArray());
        foreach (var (name, original) in oldTypes)
        {
            if (!newTypes.TryGetValue(name, out var candidate)) continue;
            counts["types"]++; counts["fields"] += original.Fields.Count; counts["properties"] += original.Properties.Count; counts["events"] += original.Events.Count;
            Difference("type metadata", name, TypeShape(original), TypeShape(candidate));
            Difference("fields", name, original.Fields.Select(FieldShape).ToArray(), candidate.Fields.Select(FieldShape).ToArray());
            Difference("properties", name, original.Properties.Select(PropertyShape).ToArray(), candidate.Properties.Select(PropertyShape).ToArray());
            Difference("events", name, original.Events.Select(EventShape).ToArray(), candidate.Events.Select(EventShape).ToArray());
            var oldMethods = original.Methods.ToDictionary(m => Normalize(m.FullName));
            var newMethods = candidate.Methods.ToDictionary(m => Normalize(m.FullName));
            Difference("method inventory", name, oldMethods.Keys.Order().ToArray(), newMethods.Keys.Order().ToArray());
            foreach (var (methodName, method) in oldMethods)
            {
                if (!newMethods.TryGetValue(methodName, out var target)) continue;
                counts["methods"]++;
                Difference("method metadata", methodName, MethodShape(method), MethodShape(target));
                if (method.HasBody) counts["bodies"]++;
                Difference("own symbolic body", methodName, method.HasBody ? Body(method.Body) : null, target.HasBody ? Body(target.Body) : null);
            }
        }
        const string typeName = "System.Windows.Threading.DispatcherOperation";
        var canonicalType = reference.MainModule.GetType(typeName);
        var actualType = newTypes[typeName];
        var canonical = new[] { "get_Priority", "set_Priority" }.Select(name =>
        {
            var expected = canonicalType.Methods.Single(m => m.Name == name);
            var actual = actualType.Methods.Single(m => m.Name == name);
            return new { name, rawEqual = Equal(MethodShape(expected), MethodShape(actual)), expected = MethodShape(expected), actual = MethodShape(actual) };
        }).ToArray();
        const string dispatcher = "System.Windows.Threading.Dispatcher";
        var expectedChanges = new HashSet<string>(StringComparer.Ordinal)
        {
            "method inventory|" + dispatcher, "method inventory|" + typeName, "fields|" + typeName, "properties|" + typeName,
            "method metadata|System.Windows.Threading.DispatcherPriority " + typeName + "::get_Priority()",
            "own symbolic body|System.Void " + typeName + "::.ctor(System.Windows.Threading.Dispatcher,System.Delegate,System.Windows.Threading.DispatcherPriority,System.Boolean,System.Object)",
            "own symbolic body|System.Windows.Threading.DispatcherOperationStatus " + typeName + "::get_Status()",
            "own symbolic body|System.Windows.Threading.DispatcherPriority " + typeName + "::get_Priority()",
            "own symbolic body|System.Boolean " + typeName + "::ClaimAbortedStatus()",
        };
        void Check(bool value, string message) { if (!value) failures.Add(message); }
        Check(expectedChanges.SetEquals(changes.Select(c => c.Category + "|" + c.Name)), "Exact feature-only change inventory differs.");
        var added = new List<object>();
        foreach (var name in new[] { dispatcher, typeName })
        {
            var oldMethods = oldTypes[name].Methods.Select(m => m.FullName).ToHashSet(StringComparer.Ordinal);
            var actualAdded = newTypes[name].Methods.Where(m => !oldMethods.Contains(m.FullName)).ToArray();
            var expectedNames = name == dispatcher ? new[] { "CanChangePriority", "RequeueDelayedPriority", "RequeueReadyPriority", "SetOperationPriority" } :
                new[] { "ClaimAfterPriorityChange", "TryBeginPriorityChange", "EndPriorityChange", "SetPriorityCore", "set_Priority" };
            if (name == dispatcher && framework == ".NETCoreApp,Version=v8.0")
                expectedNames = [.. expectedNames, "SetPriorityWithPool", "SetPriorityWithBuffer", "RemoveReadyIdentity", "RemoveDelayedIdentity"];
            Check(actualAdded.Select(m => m.Name).Order().SequenceEqual(expectedNames.Order()), name + ": exact added methods");
            Check(actualAdded.All(m => m.Name == "set_Priority" ? m.IsPublic && !m.IsVirtual && !m.IsStatic : !m.IsPublic && !m.IsFamily && !m.IsFamilyOrAssembly),
                name + ": only canonical setter is newly visible");
            added.AddRange(actualAdded.Select(m => new { metadata = MethodShape(m), ownBody = Body(m.Body) }));
        }
        var originalOperation = oldTypes[typeName];
        var oldField = originalOperation.Fields.Single(f => f.Name == "<Priority>k__BackingField");
        var newField = actualType.Fields.Single(f => f.Name == "_priority");
        var marker = actualType.Fields.Single(f => f.Name == "PriorityChanging");
        Check(oldField.IsPrivate && oldField.IsInitOnly && oldField.FieldType.FullName == "System.Windows.Threading.DispatcherPriority" &&
            newField.IsPrivate && !newField.IsInitOnly && newField.FieldType.FullName == "System.Int32" && !newField.HasCustomAttributes,
            "Exact existing priority slot migration differs.");
        Check(marker.IsPrivate && marker.IsStatic && marker.IsLiteral && Equals(marker.Constant, -1), "Exact static marker differs.");
        Check(Equal(originalOperation.Fields.Where(f => f != oldField).Select(FieldShape), actualType.Fields.Where(f => f != newField && f != marker).Select(FieldShape)),
            "Other operation fields differ.");
        Check(originalOperation.Fields.Count(f => !f.IsStatic) == actualType.Fields.Count(f => !f.IsStatic), "Operation instance field count grew.");
        var oldProperty = originalOperation.Properties.Single(p => p.Name == "Priority");
        var newProperty = actualType.Properties.Single(p => p.Name == "Priority");
        var oldPropertyNode = JsonSerializer.SerializeToNode(PropertyShape(oldProperty))!;
        var newPropertyNode = JsonSerializer.SerializeToNode(PropertyShape(newProperty))!;
        newPropertyNode["Setter"] = null;
        Check(oldProperty.SetMethod is null && newProperty.SetMethod?.Name == "set_Priority" && JsonNode.DeepEquals(oldPropertyNode, newPropertyNode), "Priority setter-only property change differs.");
        var oldGetter = originalOperation.Methods.Single(m => m.Name == "get_Priority");
        var newGetter = actualType.Methods.Single(m => m.Name == "get_Priority");
        var oldGetterNode = JsonSerializer.SerializeToNode(MethodShape(oldGetter))!;
        var newGetterNode = JsonSerializer.SerializeToNode(MethodShape(newGetter))!;
        oldGetterNode["Attrs"] = new JsonArray();
        Check(Attrs(oldGetter.CustomAttributes).SequenceEqual(new[] { "System.Runtime.CompilerServices.CompilerGeneratedAttribute:01000000" }) &&
            !newGetter.HasCustomAttributes && JsonNode.DeepEquals(oldGetterNode, newGetterNode), "Only former auto-getter CompilerGenerated carrier may disappear.");
        var oldClosure = oldTypes[typeName + "/<>c"];
        var newClosure = newTypes[typeName + "/<>c"];
        var oldLambda = oldClosure.Methods.Single(m => m.Name == "<RegisterCancellation>b__31_0");
        var newLambda = newClosure.Methods.Single(m => m.Name == "<RegisterCancellation>b__36_0");
        Check(!oldClosure.Methods.Any(m => m.Name == newLambda.Name) && !newClosure.Methods.Any(m => m.Name == oldLambda.Name), "Generated mapping is not unique.");
        Check(Equal(MethodShape(oldLambda), MethodShape(newLambda)) && Equal(Body(oldLambda.Body), Body(newLambda.Body)), "Mapped cancellation lambda metadata/body differs.");
        Check(Equal(oldClosure.Fields.Select(FieldShape), newClosure.Fields.Select(FieldShape)), "Mapped cancellation fields differ.");
        var oldRegistration = originalOperation.Methods.Single(m => m.Name == "RegisterCancellation");
        var newRegistration = actualType.Methods.Single(m => m.Name == "RegisterCancellation");
        Check(Equal(Body(oldRegistration.Body), Body(newRegistration.Body)), "Mapped sole owning registration callsite differs.");
        Check(newRegistration.Body.Instructions.Count(i => i.Operand is MethodReference m && m.FullName == newLambda.FullName) == 1 &&
            oldRegistration.Body.Instructions.Count(i => i.Operand is MethodReference m && m.FullName == oldLambda.FullName) == 1, "Expected unique registration delegate callsite missing.");
        Check(canonical.All(row => row.rawEqual), "Raw canonical getter/setter declarations differ.");
        Console.WriteLine(JsonSerializer.Serialize(new { passed = failures.Count == 0, framework, before = Hash(args[0]), after = Hash(args[1]), reference = Hash(args[2]), counts, changes, canonical, added,
            generatedMapping = new { exactPairs = CompilerSymbols.Pairs, oldLambda = oldLambda.FullName, newLambda = newLambda.FullName,
                rawOldBody = RawBody(oldLambda.Body), rawNewBody = RawBody(newLambda.Body), rawOldFields = oldClosure.Fields.Select(f => f.FullName), rawNewFields = newClosure.Fields.Select(f => f.FullName),
                normalizedFieldsAndLambdaAndUniqueOwningRegistrationBodyExact = true }, failures,
            qualification = "All own WB metadata and symbolic bodies/locals/EH outside exact feature change inventory remain equal. Only two exact generated symbols map after unique lambda metadata/body/field and owning-callsite comparison. Original raw discovery retained. Assembly attributes/MVID/PDB/build transport excluded. No reference body accessed. Canonical WindowsBase versus private RPF.WindowsBase ownership intentional." }, new JsonSerializerOptions { WriteIndented = true }));
        return failures.Count == 0 ? 0 : 1;
    }
    private sealed record Change(string Category, string Name, object? Before, object? After);
    private static object RawBody(MethodBody b) => new { b.InitLocals, b.MaxStackSize, Instructions = b.Instructions.Select(i => new { i.Offset, Op = i.OpCode.Code.ToString(), Operand = i.Operand is MemberReference m ? m.FullName : Symbol(i.Operand) }) };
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
    internal static readonly KeyValuePair<string, string>[] Pairs =
    [
        new("System.Windows.Threading.DispatcherOperation/<>c::<>9__36_0", "System.Windows.Threading.DispatcherOperation/<>c::<>9__31_0"),
        new("System.Windows.Threading.DispatcherOperation/<>c::<RegisterCancellation>b__36_0", "System.Windows.Threading.DispatcherOperation/<>c::<RegisterCancellation>b__31_0"),
    ];
}

}
