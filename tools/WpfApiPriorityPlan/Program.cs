using System.Security.Cryptography;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args is ["self-test"]) { SelfTest(); return; }
        if (args.Length == 4 && args[0] == "manifest")
        {
            if (File.Exists(args[3])) throw new IOException("Manifest output must be new.");
            var document = JsonNode.Parse(File.ReadAllText(args[1]))!;
            var manifest = (document["inputs"]?["auditManifest"] ?? document).DeepClone().AsObject();
            var reference = new JsonArray();
            foreach (var name in Scope.Names)
            {
                var path = Path.Combine(Path.GetFullPath(args[2]), name + ".dll");
                var hasReferenceAttribute = ReferenceAttributePresent(path);
                if (!hasReferenceAttribute && name != "System.Printing") throw new InvalidDataException("Unreviewed reference-attribute exception: " + name);
                reference.Add(new JsonObject
                {
                    ["role"] = "wpf",
                    ["requireReferenceAssembly"] = hasReferenceAttribute,
                    ["file"] = JsonSerializer.SerializeToNode(Guard.Read(path))
                });
            }
            manifest["reference"] = reference;
            manifest["referenceAttributePolicy"] = "All reference inputs require ReferenceAssemblyAttribute except SHA-pinned desktop reference-pack System.Printing.dll; its public declarations are inventoried without reading bodies or claiming a body-free facade.";
            File.WriteAllText(args[3], manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            return;
        }
        if (args.Length != 4 || args[0] != "plan")
            throw new ArgumentException("Usage: self-test | manifest PINNED-INPUTS.json REFERENCE-DIRECTORY NEW-MANIFEST.json | plan AUDIT-OUTPUT-DIRECTORY AUDIT-INPUTS.json NEW-WORKLIST.json");
        if (File.Exists(args[3])) throw new IOException("Worklist output must be new.");
        Plan(args);
    }
    private static void Plan(string[] args)
    {
        var directory = Path.GetFullPath(args[1]);
        var referenceFile = Path.Combine(directory, "reference-declarations.jsonl");
        var comparisonsFile = Path.Combine(directory, "type-comparisons.jsonl");
        var executionFile = Path.Combine(directory, "execution.json");
        var execution = JsonElement.Parse(File.ReadAllText(executionFile));
        if (execution.GetProperty("inputManifestSHA256").GetString() != Guard.Read(Path.GetFullPath(args[2])).sha256)
            throw new InvalidDataException("Audit execution does not match the supplied manifest.");
        var references = Lines(referenceFile).Select(ReadType).ToArray();
        var comparisons = Lines(comparisonsFile).ToDictionary(x => x.GetProperty("assembly").GetString() + ":" + x.GetProperty("type").GetString(), x => x);
        var nodes = references.ToDictionary(t => t.Id, t => new Node(t, comparisons[t.Id]), StringComparer.Ordinal);
        BuildGraph(nodes);
        var ordered = OrderGraph(nodes);
        WritePlan(args, referenceFile, comparisonsFile, executionFile, ordered);
        Console.WriteLine($"{ordered.Count} types, {ordered.Count(n => !n.Missing)} present, {ordered.Count(n => n.Missing)} absent; {ordered.Sum(n => n.Parents.Count)} ordered edges; no cycles.");
    }
    private static void BuildGraph(Dictionary<string, Node> nodes)
    {
        var byName = nodes.Values.GroupBy(n => n.Type.Name).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        foreach (var node in nodes.Values)
        {
            var dependencies = new[] { node.Type.Base }.Concat(node.Type.Interfaces).Where(x => x.Length > 0).Select(Normalize).ToList();
            foreach (var dependency in dependencies.Distinct(StringComparer.Ordinal))
            {
                if (dependency == node.Type.Name) throw new InvalidDataException("Self inheritance edge: " + dependency);
                if (!byName.TryGetValue(dependency, out var choices)) { node.External.Add(dependency); continue; }
                if (choices.Length != 1) throw new InvalidDataException("Ambiguous base/interface owner; encoded assembly scope required: " + node.Type.Id + " -> " + dependency);
                var parent = choices[0];
                node.Parents.Add(parent); parent.Children.Add(node);
            }
            var nesting = node.Type.Name.LastIndexOf('+');
            if (nesting > 0)
            {
                var containingId = node.Type.Assembly + ":" + node.Type.Name[..nesting];
                if (!nodes.TryGetValue(containingId, out var containing)) throw new InvalidDataException("Missing containing type: " + containingId);
                if (!node.Parents.Contains(containing)) { node.Parents.Add(containing); containing.Children.Add(node); }
            }
        }
        foreach (var node in nodes.Values)
        {
            var descendants = Descendants(node, []);
            node.Fanout = descendants.Count;
            node.EffectiveWave = descendants.Append(node).Min(x => x.Wave);
        }
    }
    private static List<Node> OrderGraph(Dictionary<string, Node> nodes)
    {
        var remaining = nodes.Values.ToDictionary(n => n, n => n.Parents.Count);
        var ready = nodes.Values.Where(n => remaining[n] == 0).ToList();
        var ordered = new List<Node>();
        while (ready.Count > 0)
        {
            ready.Sort((a, b) =>
            {
                var wave = a.EffectiveWave.CompareTo(b.EffectiveWave);
                if (wave != 0) return wave;
                var fanout = b.Fanout.CompareTo(a.Fanout);
                if (fanout != 0) return fanout;
                var existing = a.Missing.CompareTo(b.Missing);
                if (existing != 0) return existing;
                return StringComparer.Ordinal.Compare(a.Type.Id, b.Type.Id);
            });
            var next = ready[0]; ready.RemoveAt(0); next.Rank = ordered.Count + 1; ordered.Add(next);
            foreach (var child in next.Children) if (--remaining[child] == 0) ready.Add(child);
        }
        if (ordered.Count != nodes.Count) throw new InvalidDataException("Cycle in inheritance/interface/nesting graph; no worklist emitted.");
        foreach (var node in ordered)
        {
            node.Depth = node.Parents.Count == 0 ? 0 : node.Parents.Max(p => p.Depth) + 1;
            if (node.Parents.Any(p => p.Rank >= node.Rank)) throw new InvalidDataException("Ordering invariant failed.");
        }
        return ordered;
    }
    private static void WritePlan(string[] args, string referenceFile, string comparisonsFile, string executionFile, List<Node> ordered)
    {
        var manifestGuard = Guard.Read(Path.GetFullPath(args[2]));
        var manifestNode = JsonNode.Parse(File.ReadAllText(args[2]))!;
        foreach (var item in manifestNode["reference"]!.AsArray().Concat(manifestNode["candidate"]!.AsArray())) Verify(item!["file"]!);
        foreach (var item in manifestNode["evidence"]!.AsArray()) Verify(item!);
        var result = new
        {
            schemaVersion = 1,
            baseline = "Exact reference/candidate assembly SHA256 identities in inputs.auditManifest; this worklist describes these frozen binaries only.",
            referenceVersion = "10.0.13",
            inventoryScope = $"Public/protected TypeDefs in {Scope.Names.Length} selected WPF and shared document/automation/interop reference assemblies. Entire WinForms and BCL are external dependencies. Exported type forwards are not duplicate TypeDefs.",
            orderRule = "Kahn topological order: all in-scope direct base types, directly implemented interfaces and containing types precede a dependent. Among eligible nodes use earliest descendant delivery wave, transitive fanout descending, existing types before missing types, then ordinal type name. Presence never closes a prerequisite.",
            declarationCaveats = new[] { "Missing rows are declared-placement/signature debt, not independently confirmed call failures; inherited declarations can satisfy calls.", "Interfaces are encoded direct interfaces, without transitive generic substitution. Generic definition edges are normalized; concrete generic arguments and member-signature dependency cycles are outside this DAG.", "Behavior, custom attributes/defaults, XAML/BAML integration, threading, allocations, rendering and native platform compatibility require separate verification. No row is certified complete by this inventory.", "Windows interop contracts require explicit portable behavior policy; inventory inclusion does not imply OS services can be reproduced identically on Linux/macOS.", "WebBrowser and BrowserInteropHelper are user-owned excluded work; inventory rows are retained without implementation authorization." },
            totals = new { referenceTypes = ordered.Count, presentTypes = ordered.Count(n => !n.Missing), absentTypes = ordered.Count(n => n.Missing), excludedTypes = ordered.Count(n => n.Excluded), dependencyEdges = ordered.Sum(n => n.Parents.Count), topologicalOrderVerified = true, certifiedCompleteTypes = 0 },
            assemblies = ordered.GroupBy(n => n.Type.Assembly).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new { name = g.Key, classification = Scope.Classification(g.Key), referenceTypes = g.Count(), presentTypes = g.Count(n => !n.Missing), absentTypes = g.Count(n => n.Missing) }),
            inputs = new { manifest = manifestGuard, referenceDeclarations = Guard.Read(referenceFile), typeComparisons = Guard.Read(comparisonsFile), auditExecution = Guard.Read(executionFile), auditManifest = manifestNode },
            completionGates = new[] { "Exact public/protected type and callable contracts, assembly facade identity, inheritance and override slots", "Operational behavior with genuine reference-compiled callers and negative cases; no placeholder APIs", "Real XAML/BAML, resource/binding/template integration and dashboard examples where applicable", "Thread ownership, lifetime/leak and bounded memory behavior", "Local functional/regression tests and visual verification where applicable", "Measured allocations and microbenchmarks; optimize without changing canonical API", "Linux and Windows native validation; macOS validation pending available host; Android/iOS later", "README/documentation updated and reviewed unsigned feature commit" },
            workItems = ordered.Select(n => new
            {
                rank = n.Rank,
                id = n.Type.Id,
                type = n.Type.Name,
                assembly = n.Type.Assembly,
                kind = n.Type.Kind,
                deliveryWave = n.Wave,
                effectiveDependencyWave = n.EffectiveWave,
                inheritanceDepth = n.Depth,
                transitiveDependentTypes = n.Fanout,
                prerequisites = n.Parents.OrderBy(p => p.Rank).Select(p => p.Type.Id),
                externalPrerequisites = n.External.Order(StringComparer.Ordinal),
                declarationState = n.Missing ? "absent" : "present-with-unverified-contract-and-behavior",
                implementationState = n.Excluded ? "excluded-user-owned" : "not-certified-complete",
                referenceDeclaredRows = n.Comparison.GetProperty("referenceDeclarationRows").GetInt32(),
                declaredSdkSignatureDebtRows = n.Comparison.GetProperty("missingSdkSignatureRows").GetInt32(),
                declaredExactContractDebtRows = n.Comparison.GetProperty("missingExactDeclarationRows").GetInt32(),
                baseMatches = n.Comparison.GetProperty("baseMatches").GetBoolean(),
                interfacesMatch = n.Comparison.GetProperty("interfacesMatch").GetBoolean(),
                typeShapeMatches = n.Comparison.GetProperty("typeShapeMatches").GetBoolean(),
                assemblyOwnerMatchesOrForwarded = n.Comparison.GetProperty("assemblyOwnerMatchesOrForwarded").GetBoolean(),
                unresolvedPrerequisites = n.Parents.Where(p => p.Missing).OrderBy(p => p.Rank).Select(p => p.Type.Id)
            })
        };
        File.WriteAllText(args[3], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

    static IEnumerable<JsonElement> Lines(string file) => File.ReadLines(file).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => JsonElement.Parse(l));
    static RefType ReadType(JsonElement x)
    {
        var parent = x.GetProperty("baseType").GetString()!;
        var kind = x.GetProperty("interface").GetBoolean() ? "interface" : parent == "System.Enum" ? "enum" : parent == "System.ValueType" ? "struct" : parent is "System.Delegate" or "System.MulticastDelegate" ? "delegate" : x.GetProperty("abstract").GetBoolean() && x.GetProperty("sealed").GetBoolean() ? "static-class" : "class";
        return new(x.GetProperty("fullName").GetString()!, x.GetProperty("assembly").GetString()!, parent, x.GetProperty("interfaces").EnumerateArray().Select(i => i.GetString()!).ToArray(), kind);
    }
    static string Normalize(string name)
    {
        name = name.Replace("class ", "", StringComparison.Ordinal).Replace("valuetype ", "", StringComparison.Ordinal);
        var generic = name.IndexOf('<');
        if (generic < 0) return name;
        var prefix = name[..generic];
        if (prefix.Contains('`', StringComparison.Ordinal)) return prefix;
        var depth = 0; var arity = 1;
        foreach (var c in name.AsSpan(generic + 1)) { if (c == '<') depth++; else if (c == '>') { if (depth-- == 0) break; } else if (c == ',' && depth == 0) arity++; }
        return prefix + "`" + arity;
    }
    static HashSet<Node> Descendants(Node node, HashSet<Node> visiting)
    {
        if (!visiting.Add(node)) throw new InvalidDataException("Inheritance cycle: " + node.Type.Name);
        var result = new HashSet<Node>();
        foreach (var child in node.Children) { result.Add(child); result.UnionWith(Descendants(child, visiting)); }
        visiting.Remove(node); return result;
    }
    static void Verify(JsonNode value)
    {
        var guard = JsonSerializer.Deserialize<Guard>(value.ToJsonString())!;
        if (Guard.Read(guard.path) != guard) throw new InvalidDataException("Guard mismatch: " + guard.path);
    }
    static bool ReferenceAttributePresent(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        foreach (var handle in reader.GetAssemblyDefinition().GetCustomAttributes())
        {
            var constructor = reader.GetCustomAttribute(handle).Constructor;
            if (constructor.Kind != HandleKind.MemberReference) continue;
            var parent = reader.GetMemberReference((MemberReferenceHandle)constructor).Parent;
            if (parent.Kind != HandleKind.TypeReference) continue;
            var type = reader.GetTypeReference((TypeReferenceHandle)parent);
            if (reader.GetString(type.Namespace) == "System.Runtime.CompilerServices" && reader.GetString(type.Name) == "ReferenceAssemblyAttribute") return true;
        }
        return false;
    }
    private static void SelfTest()
    {
        static RefType Type(string name, string parent = "System.Object", string[]? interfaces = null, string assembly = "Fixture") => new(name, assembly, parent, interfaces ?? [], "class");
        static Dictionary<string, Node> Nodes(IEnumerable<RefType> types) => types.ToDictionary(t => t.Id, t => new Node(t, JsonElement.Parse("{\"missingType\":true,\"excludedByTaskScope\":false}")), StringComparer.Ordinal);
        static void Check(bool condition, string description) { if (!condition) throw new InvalidDataException("Self-test failed: " + description); }
        static void Reject<T>(Action action, string description) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new InvalidDataException("Self-test expected rejection: " + description);
        }
        var types = new[] { Type("Root"), Type("Left", "Root", ["Root"]), Type("Right", "Root"), Type("Leaf", "Left", ["Right"]), Type("Outer`1"), Type("Outer`1+Inner`1") };
        var nodes = Nodes(types); BuildGraph(nodes); var ordered = OrderGraph(nodes);
        Check(nodes["Fixture:Root"].Fanout == 3, "diamond descendants counted once");
        Check(nodes["Fixture:Left"].Parents.Count == 1, "duplicate dependency edges collapsed");
        Check(nodes["Fixture:Root"].External.SequenceEqual(["System.Object"]), "external base retained");
        Check(nodes["Fixture:Leaf"].Missing, "missing declaration retained");
        Check(nodes["Fixture:Leaf"].Depth == 2, "derived depth");
        Check(nodes["Fixture:Outer`1+Inner`1"].Parents.Single().Type.Name == "Outer`1", "nested generic containing type");
        Check(ordered.All(n => n.Parents.All(p => p.Rank < n.Rank)), "base/interface/containing ordering");
        var reverse = Nodes(types.Reverse()); BuildGraph(reverse);
        Check(ordered.Select(n => n.Type.Id).SequenceEqual(OrderGraph(reverse).Select(n => n.Type.Id)), "determinism across enumeration order");
        Check(Normalize("class Generic<System.String>") == "Generic`1", "generic definition without encoded arity");
        Check(Normalize("Generic`2<System.String,Other<System.Int32>>") == "Generic`2", "encoded generic arity");
        Check(Normalize("Generic<System.String,Other<System.Int32,System.Boolean>>") == "Generic`2", "nested generic argument commas");
        Check(Normalize("Outer`1+Inner`1<System.String,System.Int32>") == "Outer`1+Inner`1", "nested generic definition");
        Reject<InvalidDataException>(() => BuildGraph(Nodes([Type("A", "B"), Type("B", "A")])), "inheritance cycle");
        Reject<InvalidDataException>(() => BuildGraph(Nodes([Type("A", "A")])), "self edge");
        Reject<InvalidDataException>(() => BuildGraph(Nodes([Type("Missing+Nested")])), "absent containing type");
        Reject<ArgumentException>(() => Nodes([Type("Duplicate"), Type("Duplicate")]), "duplicate assembly/type identity");
        var duplicateNames = Nodes([Type("Shared", assembly: "One"), Type("Shared", assembly: "Two")]); BuildGraph(duplicateNames);
        Check(OrderGraph(duplicateNames).Count == 2, "same names in distinct assemblies retained");
        Reject<InvalidDataException>(() => BuildGraph(Nodes([Type("Shared", assembly: "One"), Type("Shared", assembly: "Two"), Type("Derived", "Shared", assembly: "One")])), "ambiguous owner even with same-assembly alternative");
        Reject<JsonException>(() => JsonElement.Parse("{malformed"), "malformed input JSON");
        Console.WriteLine("Self-test PASS: 19 graph, identity, generic normalization, rejection and determinism checks.");
    }
}
internal sealed record Guard(string path, string sha256, long bytes)
{
    internal static Guard Read(string path) => new(path, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), new FileInfo(path).Length);
}
internal sealed record RefType(string Name, string Assembly, string Base, string[] Interfaces, string Kind)
{
    internal string Id => Assembly + ":" + Name;
}
internal sealed class Node(RefType type, JsonElement comparison)
{
    internal RefType Type { get; } = type;
    internal JsonElement Comparison { get; } = comparison;
    internal bool Missing => Comparison.GetProperty("missingType").GetBoolean();
    internal bool Excluded => Comparison.GetProperty("excludedByTaskScope").GetBoolean();
    internal List<Node> Parents { get; } = [];
    internal List<Node> Children { get; } = [];
    internal List<string> External { get; } = [];
    internal int Fanout { get; set; }
    internal int Rank { get; set; }
    internal int Depth { get; set; }
    internal int EffectiveWave { get; set; }
    internal int Wave { get; } = Scope.Wave(type.Name);
}
internal static class Scope
{
    internal static readonly string[] Names = ["WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "PresentationFramework.Aero", "PresentationFramework.Aero2", "PresentationFramework.AeroLite", "PresentationFramework.Classic", "PresentationFramework.Luna", "PresentationFramework.Royale", "PresentationUI", "ReachFramework", "System.Printing", "System.Windows.Controls.Ribbon", "UIAutomationClient", "UIAutomationClientSideProviders", "UIAutomationProvider", "UIAutomationTypes", "WindowsFormsIntegration", "System.Windows.Input.Manipulations", "System.Windows.Presentation", "System.IO.Packaging"];
    internal static string Classification(string name) => name == "System.IO.Packaging" ? "shared-document-dependency" : name.StartsWith("UIAutomation", StringComparison.Ordinal) ? "shared-desktop-automation" : name == "WindowsFormsIntegration" ? "WPF-WinForms-interop-contracts" : "WPF-framework-or-theme";
    internal static int Wave(string name)
    {
        if (name is "System.Windows.Threading.DispatcherObject" or "System.Windows.DependencyObject" or "System.Windows.DependencyProperty" or "System.Windows.DependencyPropertyKey" or "System.Windows.PropertyMetadata" or "System.Windows.UIPropertyMetadata" or "System.Windows.FrameworkPropertyMetadata" or "System.Windows.Freezable" || name.StartsWith("System.Windows.Threading.", StringComparison.Ordinal) || name.StartsWith("System.Windows.Markup.", StringComparison.Ordinal) || name.StartsWith("System.Xaml.", StringComparison.Ordinal)) return 0;
        if (name.StartsWith("System.Windows.Data.", StringComparison.Ordinal) || name is "System.Windows.Media.Visual" or "System.Windows.UIElement" or "System.Windows.ContentElement" or "System.Windows.FrameworkElement" or "System.Windows.FrameworkContentElement" or "System.Windows.ResourceDictionary" or "System.Windows.NameScope" or "System.Windows.FrameworkTemplate" or "System.Windows.Style" or "System.Windows.SetterBase" or "System.Windows.Setter" or "System.Windows.TriggerBase" or "System.Windows.EventManager" or "System.Windows.RoutedEvent" or "System.Windows.RoutedEventArgs" or "System.Windows.Application") return 1;
        if (name.StartsWith("System.Windows.Input.", StringComparison.Ordinal) || name.StartsWith("System.ComponentModel.", StringComparison.Ordinal) || name is "System.Windows.Controls.Control" or "System.Windows.Controls.ContentControl" or "System.Windows.Controls.UserControl" or "System.Windows.Controls.Panel" or "System.Windows.Controls.UIElementCollection" or "System.Windows.Controls.ItemsControl" or "System.Windows.Controls.ItemCollection" or "System.Windows.Controls.ItemContainerGenerator" or "System.Windows.Controls.Primitives.Selector" or "System.Windows.Controls.Primitives.ButtonBase") return 2;
        if (name.StartsWith("System.Windows.Controls.", StringComparison.Ordinal) || name == "System.Windows.Window" || name.StartsWith("System.Windows.Navigation.", StringComparison.Ordinal)) return 3;
        return 4;
    }
}
