using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuinePublicObservation()
    {
        using var expectedStream = typeof(Contracts).Assembly.GetManifestResourceStream("genuine-observations.json") ?? throw new InvalidOperationException("Genuine oracle observations are required.");
        var expected = JsonSerializer.Deserialize<SortedDictionary<string, string>>(expectedStream)!;
        var actual = Calls.Observe();
        Require(expected.Count == actual.Count, $"Oracle row count: expected {expected.Count}, actual {actual.Count}");
        var differences = expected.Where(pair => !actual.TryGetValue(pair.Key, out var result) || result != pair.Value)
            .Select(pair => $"{pair.Key}: expected [{pair.Value}], actual [{actual.GetValueOrDefault(pair.Key, "<missing>")}]").ToArray();
        Require(differences.Length == 0, string.Join(Environment.NewLine, differences));
    }

    [Test]
    public void CanonicalTypedConsumerAndMetadataAttributeResolveThePublicConverter()
    {
        var key = new ComponentResourceKey(typeof(Contracts), "accent");
        var map = new Dictionary<ResourceKey, string> { [key] = "blue" };
        Require(map[new ComponentResourceKey(typeof(Contracts), "accent")] == "blue", "Component keys work through ResourceKey in a consumer dictionary.");
        var attribute = typeof(ComponentResourceKey).GetCustomAttributesData().Single();
        Require(attribute.AttributeType == typeof(System.ComponentModel.TypeConverterAttribute), "Canonical converter attribute type.");
        Require(attribute.Constructor.GetParameters().Single().ParameterType == typeof(Type), "The converter attribute uses its Type constructor.");
        Require(Equals(attribute.ConstructorArguments.Single().Value, typeof(ComponentResourceKeyConverter)), "The converter attribute identifies the public converter.");
        Require(typeof(ComponentResourceKeyConverter).BaseType!.FullName == "System.Windows.ExpressionConverter", "Canonical converter inheritance.");
        Require(typeof(ComponentResourceKey).BaseType == typeof(ResourceKey), "Canonical key inheritance.");
    }

    [Test]
    public void LoadedProductAndCanonicalCallerMatchImmutableIndependentPrelaunchPins()
    {
        var manifestPath = Environment.GetEnvironmentVariable("COMPONENT_RESOURCE_KEY_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().ToArray();
        var expectedAssemblies = new[] { typeof(ComponentResourceKey).Assembly, typeof(ComponentResourceKeyConverter).BaseType!.Assembly, typeof(MarkupExtension).Assembly, typeof(Calls).Assembly };
        foreach (var assembly in expectedAssemblies.Concat(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && bindings.Any(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(a.Location)))).Distinct())
        {
            var row = bindings.Single(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == row.GetProperty("runtime").GetString(), "Runtime loaded path: " + assembly.FullName);
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == row.GetProperty("mvid").GetString(), "Runtime loaded MVID: " + assembly.FullName);
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
