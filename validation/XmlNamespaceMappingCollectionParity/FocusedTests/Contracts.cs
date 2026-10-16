using System.Reflection;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Markup;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryAvailableGenuineObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!;
        var actual = Calls.Run();
        string output = Environment.GetEnvironmentVariable("XML_MAPPING_COLLECTION_OBSERVATIONS") ?? throw new InvalidOperationException("Observation path required");
        File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        var receipt = ObservationComparison.Compare(expected, actual);
        File.WriteAllText(output + ".scope.json", JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void LoadedActorDependenciesAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XML_MAPPING_COLLECTION_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(XmlNamespaceMappingCollection).Assembly, typeof(IAddChild).Assembly, typeof(Calls).Assembly, typeof(InheritanceCalls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().Where(binding => Path.GetFileName(binding.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location)).ToArray();
            if (bindings.Length == 0) continue;
            Require(bindings.Length == 1 && assembly.Location == bindings[0].GetProperty("runtime").GetString(), "Every loaded pinned assembly path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == bindings[0].GetProperty("mvid").GetString(), "Every loaded pinned assembly MVID");
        }
    }

    [Test]
    public void CanonicalInheritanceCallerMatchesAllGenuineResults()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "inheritance-oracle.json")))!;
        var actual = InheritanceCalls.Run();
        string output = Environment.GetEnvironmentVariable("XML_MAPPING_COLLECTION_OBSERVATIONS") ?? throw new InvalidOperationException("Observation path required");
        File.WriteAllText(output + ".inheritance.json", JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(expected.Length == 51 && actual.Length == expected.Length, "All inheritance oracle rows retained");
        Require(expected.SequenceEqual(actual), string.Join("\n", expected.Zip(actual).Where(pair => pair.First != pair.Second).Select(pair => "Expected " + pair.First + "\nActual " + pair.Second)));
    }

    [Test]
    public void CollectionHasCanonicalInternalMarkupMarker()
    {
        var marker = typeof(XmlNamespaceMappingCollection).GetInterfaces().Single(type => type.Name == "IAddChildInternal");
        Require(marker.IsNotPublic && marker.IsInterface && marker.Assembly == typeof(IAddChild).Assembly, "Internal PresentationCore marker identity");
        Require(marker.GetInterfaces().SequenceEqual(new[] { typeof(IAddChild) }) && marker.GetMethods().Length == 0, "Marker contract");
        Require(marker.GetCustomAttributesData().Count == 0, "Marker attributes");
        var mapping = typeof(XmlNamespaceMappingCollection).GetInterfaceMap(typeof(IAddChild));
        Require(mapping.TargetMethods.All(method => method.IsPrivate && method.IsFinal && method.IsVirtual), "Explicit markup dispatch");
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
