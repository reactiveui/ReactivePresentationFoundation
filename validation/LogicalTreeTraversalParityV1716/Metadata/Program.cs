using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length > 0 && args[0] is "scope-compare" or "scope-export")
{
    var export = args[0] == "scope-export";
    if (args.Length != (export ? 5 : 4))
        throw new ArgumentException("Use scope-compare <helper|fce> <reference-full.json> <candidate-full.json> or scope-export <helper|fce> <reference-full.json> <candidate-full.json> <output-directory>.");
    var referenceText = File.ReadAllText(args[2]);
    var candidateText = File.ReadAllText(args[3]);
    var referenceFull = ReadContract(referenceText);
    var candidateFull = ReadContract(candidateText);
    var reference = Select(args[1], referenceFull, true);
    var candidate = Select(args[1], candidateFull, false);
    var controls = CardinalityControls(args[1], referenceFull, candidateFull);
    if (export)
    {
        // The shared raw comparator owns equality and its per-leaf negative proof.
        // Preserve full inputs byte for byte alongside the projected contracts.
        var directory = Path.GetFullPath(args[4]);
        var names = new[] { "reference.full.json", "candidate.full.json", "reference.scoped.json", "candidate.scoped.json" };
        Require(!names.Select(name => Path.Combine(directory, name)).Any(path =>
            path == Path.GetFullPath(args[2]) || path == Path.GetFullPath(args[3])), "Output must not overwrite full input files");
        Directory.CreateDirectory(directory);
        File.Copy(args[2], Path.Combine(directory, names[0]), true);
        File.Copy(args[3], Path.Combine(directory, names[1]), true);
        WriteContract(Path.Combine(directory, names[2]), reference);
        WriteContract(Path.Combine(directory, names[3]), candidate);
        Console.WriteLine(JsonSerializer.Serialize(new { exported = true, scope = args[1], directory, files = names, rejectedGuardControls = controls, excludedOfficialMethod = args[1] == "helper" ? "System.Void BringIntoView(System.Windows.DependencyObject)" : null }));
    }
    else
    {
        Require(JsonNode.DeepEquals(reference, candidate), "Selected raw metadata differs");
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, scope = args[1], cardinalityGuard = true, fullSelectedMetadataEqual = true, rejectedGuardControls = controls, blocked = args[1] == "helper" ? "BringIntoView" : null }));
    }
}
else FullMetadata.Run(args);

static void Require(bool condition, string detail)
{
    if (!condition) throw new InvalidDataException("Metadata cardinality, type, or signature guard failed: " + detail);
}

static JsonObject ReadContract(string text)
{
    var contract = JsonNode.Parse(text)?["contract"] as JsonObject;
    Require(contract is not null, "Missing full contract object");
    return contract!;
}

static JsonArray Rows(JsonNode contract, string name)
{
    var rows = contract[name] as JsonArray;
    Require(rows is not null && rows.All(row => row is JsonObject), "Missing or malformed " + name);
    return rows!;
}

static bool Signature(JsonNode method, string name, string returns, params string[] parameters)
{
    return (string?)method["Name"] == name
        && (string?)method["returns"]?["type"] == returns
        && method["generics"] is JsonArray generics && generics.Count == 0
        && method["parameters"] is JsonArray actual && actual.Count == parameters.Length
        && actual.Select(p => (string?)p?["type"]).SequenceEqual(parameters);
}

static JsonObject Select(string scope, JsonObject full, bool official)
{
    Require(scope is "helper" or "fce", "Unknown scope " + scope);
    var expectedName = scope == "helper" ? "System.Windows.LogicalTreeHelper" : "System.Windows.FrameworkContentElement";
    Require((string?)full["name"] == expectedName, "Expected type " + expectedName);
    Require((string?)full["assembly"] == "PresentationFramework", "Expected PresentationFramework assembly");
    var methods = Rows(full, "methods");
    if (scope == "helper")
    {
        Require(methods.Count == (official ? 6 : 5), "Helper must have exactly six official or five candidate methods");
        foreach (var parameter in new[] { "System.Windows.DependencyObject", "System.Windows.FrameworkContentElement", "System.Windows.FrameworkElement" })
            Require(methods.Count(m => Signature(m!, "GetChildren", "System.Collections.IEnumerable", parameter)) == 1, "Exactly one GetChildren(" + parameter + ") required");
        Require(methods.Count(m => (string?)m!["Name"] == "GetChildren") == 3, "Exactly three GetChildren methods required");
        Require(methods.Count(m => Signature(m!, "GetParent", "System.Windows.DependencyObject", "System.Windows.DependencyObject")) == 1, "Exactly one canonical GetParent required");
        Require(methods.Count(m => Signature(m!, "FindLogicalNode", "System.Windows.DependencyObject", "System.Windows.DependencyObject", "System.String")) == 1, "Exactly one canonical FindLogicalNode required");
        var selected = full.DeepClone().AsObject();
        if (official)
        {
            var excluded = methods.Where(m => (string?)m!["Name"] == "BringIntoView").ToArray();
            Require(excluded.Length == 1 && Signature(excluded[0]!, "BringIntoView", "System.Void", "System.Windows.DependencyObject")
                && (string?)excluded[0]!["flags"] == "Public, Static, HideBySig"
                && (string?)excluded[0]!["convention"] == "Standard", "Only canonical public static BringIntoView may be excluded");
            selected["methods"]!.AsArray().RemoveAt(methods.IndexOf(excluded[0]));
        }
        return selected;
    }

    var getters = methods.Where(m => (string?)m!["Name"] == "get_LogicalChildren").ToArray();
    var properties = Rows(full, "properties").Where(p => (string?)p!["Name"] == "LogicalChildren").ToArray();
    Require(getters.Length == 1 && properties.Length == 1, "Exactly one LogicalChildren getter and property required");
    var getter = getters[0]!;
    var property = properties[0]!;
    Require(Signature(getter, "get_LogicalChildren", "System.Collections.IEnumerator"), "Canonical LogicalChildren getter signature required");
    Require((string?)property["type"] == "System.Collections.IEnumerator" && Rows(property, "indexes").Count == 0, "Canonical LogicalChildren property signature required");
    var accessors = Rows(property, "accessors");
    Require(accessors.Count == 1 && JsonNode.DeepEquals(accessors[0], getter), "Property must contain exactly its complete selected getter");
    var nullableAttributes = new JsonArray();
    foreach (var attribute in Rows(full, "attributes"))
        if ((string?)attribute!["type"] is "System.Runtime.CompilerServices.NullableContextAttribute" or "System.Runtime.CompilerServices.NullableAttribute")
            nullableAttributes.Add(attribute!.DeepClone());
    return new JsonObject
    {
        ["name"] = full["name"]!.DeepClone(),
        ["assembly"] = full["assembly"]!.DeepClone(),
        ["enclosingNullableAttributes"] = nullableAttributes,
        ["getter"] = getter.DeepClone(),
        ["property"] = property.DeepClone()
    };
}

static string[] CardinalityControls(string scope, JsonObject reference, JsonObject candidate)
{
    var rejected = new List<string>();
    void Reject(JsonObject original, bool official, string name, Action<JsonObject> mutate)
    {
        var changed = original.DeepClone().AsObject();
        mutate(changed);
        try { Select(scope, changed, official); }
        catch (InvalidDataException) { rejected.Add((official ? "reference/" : "candidate/") + name); return; }
        throw new InvalidOperationException("Scope guard accepted control: " + name);
    }
    foreach (var (original, official) in new[] { (reference, true), (candidate, false) })
    {
        var methodName = scope == "helper" ? "GetChildren" : "get_LogicalChildren";
        Reject(original, official, "wrong-type-name", c => c["name"] = "System.Windows.WrongType");
        Reject(original, official, "wrong-assembly", c => c["assembly"] = "WrongAssembly");
        Reject(original, official, "missing-selected-method", c =>
        {
            var methods = Rows(c, "methods");
            methods.Remove(methods.First(m => (string?)m!["Name"] == methodName));
        });
        Reject(original, official, "duplicate-selected-method", c =>
        {
            var methods = Rows(c, "methods");
            methods.Add(methods.First(m => (string?)m!["Name"] == methodName)!.DeepClone());
        });
        if (scope == "helper")
            Reject(original, official, "duplicate-overload-with-original-count", c =>
            {
                var methods = Rows(c, "methods");
                var children = methods.Where(m => (string?)m!["Name"] == "GetChildren").ToArray();
                methods[methods.IndexOf(children[1])] = children[0]!.DeepClone();
            });
        else
        {
            Reject(original, official, "missing-selected-property", c =>
            {
                var properties = Rows(c, "properties");
                properties.Remove(properties.Single(p => (string?)p!["Name"] == "LogicalChildren"));
            });
            Reject(original, official, "duplicate-selected-property", c =>
            {
                var properties = Rows(c, "properties");
                properties.Add(properties.Single(p => (string?)p!["Name"] == "LogicalChildren")!.DeepClone());
            });
            Reject(original, official, "missing-property-accessor", c => Rows(Rows(c, "properties").Single(p => (string?)p!["Name"] == "LogicalChildren")!, "accessors").Clear());
            Reject(original, official, "duplicate-property-accessor", c =>
            {
                var accessors = Rows(Rows(c, "properties").Single(p => (string?)p!["Name"] == "LogicalChildren")!, "accessors");
                accessors.Add(accessors[0]!.DeepClone());
            });
        }
    }
    if (scope == "helper")
        Reject(reference, true, "noncanonical-excluded-signature", c => Rows(c, "methods").Single(m => (string?)m!["Name"] == "BringIntoView")!["returns"]!["type"] = "System.String");
    return rejected.ToArray();
}

static void WriteContract(string path, JsonObject contract) => File.WriteAllText(path,
    new JsonObject { ["contract"] = contract }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
