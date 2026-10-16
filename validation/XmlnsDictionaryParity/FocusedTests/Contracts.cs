using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuineObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!;
        var actual = Calls.Run();
        var failures = new List<string>();
        Require(expected.Length == actual.Length, "Complete genuine observation count");
        for (int i = 0; i < actual.Length; i++)
        {
            if (expected[i] != actual[i]) failures.Add("Expected " + expected[i] + "\nActual " + actual[i]);
        }
        string? output = Environment.GetEnvironmentVariable("XMLNS_DICTIONARY_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentRecursivePrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XMLNS_DICTIONARY_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().ToArray();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic))
        {
            var binding = bindings.SingleOrDefault(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            if (binding.ValueKind == JsonValueKind.Undefined) continue;
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded dependency path: " + assembly.Location);
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID: " + assembly.Location);
        }
        foreach (var assembly in new[] { typeof(XmlnsDictionary).Assembly, typeof(Calls).Assembly, typeof(IXamlNamespaceResolver).Assembly })
        {
            var binding = bindings.Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Prebound loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Prebound loaded MVID");
        }
    }

    [Test]
    public void NestedScopesRestoreMappingsAndKeepCanonicalHistoricalCount()
    {
        var dictionary = new XmlnsDictionary();
        dictionary.Add("p", "urn:outer");
        dictionary.PushScope();
        dictionary.Add("p", "urn:inner");
        dictionary.Add("q", "urn:q");
        Require(dictionary.Count == 3 && dictionary["p"] == "urn:inner", "Scoped additions");
        dictionary.PopScope();
        Require(dictionary.Count == 3 && dictionary["p"] == "urn:outer" && dictionary["q"] is null, "Scope restoration and historical count");
        dictionary.Clear();
        Require(dictionary.Count == 0 && dictionary.Keys.Count == 0, "Clear resets active count");
    }

    [Test]
    public void PrefixAndEntryEnumeratorsAreIndependentSnapshots()
    {
        var dictionary = new XmlnsDictionary();
        dictionary.Add("p", "urn:old");
        var keys = dictionary.Keys;
        var values = dictionary.Values;
        var prefixes = ((IEnumerable)dictionary).GetEnumerator();
        var entries = ((IDictionary)dictionary).GetEnumerator();
        dictionary["p"] = "urn:new";
        dictionary.Add("q", "urn:q");
        Require(keys.Count == 1 && values.Count == 1, "Snapshot collection counts");
        Require(prefixes.MoveNext() && (string)prefixes.Current == "p" && !prefixes.MoveNext(), "Prefix snapshot");
        Require(entries.MoveNext() && (string)entries.Key == "p" && (string)entries.Value! == "urn:old" && !entries.MoveNext(), "Entry snapshot");
        entries.Reset();
        Require(entries.MoveNext(), "Snapshot enumerator reset");
    }

    [Test]
    public void ResolverConsumerSeesShadowedDeclarationsAndEmptyNamespaces()
    {
        var dictionary = new XmlnsDictionary();
        dictionary.Add("p", "urn:outer");
        dictionary.PushScope();
        dictionary.Add("p", "urn:inner");
        dictionary.Add("", "");
        VerifyResolverConsumer(dictionary);
        Require(dictionary.LookupPrefix("") == "" && dictionary.DefaultNamespace() == "", "Empty default namespace semantics");
    }

    [Test]
    public void SealedCopyRetainsScopesAndIsMutable()
    {
        var dictionary = new XmlnsDictionary();
        dictionary.Add("p", "urn:outer");
        dictionary.PushScope();
        dictionary.Add("p", "urn:inner");
        dictionary.Seal();
        var copy = new XmlnsDictionary(dictionary);
        Require(dictionary.Sealed && dictionary.IsReadOnly && !dictionary.IsFixedSize && !copy.Sealed, "Copy seal semantics");
        copy.PopScope();
        Require(copy["p"] == "urn:outer" && dictionary["p"] == "urn:inner", "Independent scope copy");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "The test intentionally compiles an interface consumer.")]
    private static void VerifyResolverConsumer(IXamlNamespaceResolver resolver)
    {
        Require(resolver.GetNamespace("p") == "urn:inner", "Resolver lookup");
        Require(resolver.GetNamespacePrefixes().Select(n => n.Prefix).SequenceEqual(new[] { "", "p", "p" }), "Resolver preserves shadowed declarations");
    }
}
