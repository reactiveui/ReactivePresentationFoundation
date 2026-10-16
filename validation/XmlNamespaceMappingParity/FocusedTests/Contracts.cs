using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Windows.Data;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuineObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!;
        var actual = Calls.Run();
        var failures = new List<string>();
        Require(expected.Length == actual.Length, "Complete row count");
        for (int i = 0; i < actual.Length; i++) if (expected[i] != actual[i]) failures.Add("Expected " + expected[i] + "\nActual " + actual[i]);
        string? output = Environment.GetEnvironmentVariable("XML_MAPPING_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XML_MAPPING_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(XmlNamespaceMapping).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
    }

    [Test]
    public void PublicProtectedContractHasCanonicalFlagsAndObliviousNullability()
    {
        var type = typeof(XmlNamespaceMapping);
        Require(type.IsPublic && type.IsClass && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(object), "Type flags");
        Require(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().SequenceEqual(new[] { typeof(ISupportInitialize) }), "Attributes and interfaces");
        var constructors = type.GetConstructors();
        Require(constructors.Length == 2 && constructors.Any(c => c.GetParameters().Length == 0), "Constructors");
        Require(constructors.Single(c => c.GetParameters().Length == 2).GetParameters().Select(p => p.Name).SequenceEqual(new[] { "prefix", "uri" }), "Constructor names");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(flags).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).ToArray();
        Require(methods.Length == 8, "All public/protected methods");
        var nullable = new NullabilityInfoContext();
        foreach (var method in methods)
        {
            Require(method.IsPublic && method.GetCustomAttributesData().Count == 0, "Public method attributes");
            Require(method.IsStatic == method.Name.StartsWith("op_", StringComparison.Ordinal), "Static flags");
            Require(method.IsVirtual == (method.Name is "Equals" or "GetHashCode"), "Virtual flags");
            Require(!method.IsFinal, "Override extensibility");
            var names = method.Name switch { "op_Equality" or "op_Inequality" => new[] { "mappingA", "mappingB" }, "Equals" => new[] { "obj" }, "set_Prefix" or "set_Uri" => new[] { "value" }, _ => Array.Empty<string>() };
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names), "Parameter names");
            foreach (var parameter in method.GetParameters().Append(method.ReturnParameter))
            {
                Require(parameter.GetCustomAttributesData().Count == 0 && !parameter.IsOptional && !parameter.HasDefaultValue, "Parameter metadata");
                if (!parameter.ParameterType.IsValueType) Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "Oblivious NRT");
            }
        }
        var map = type.GetInterfaceMap(typeof(ISupportInitialize));
        Require(map.TargetMethods.All(m => m.IsPrivate && m.IsVirtual && m.IsFinal), "Explicit initialization methods");
        Require(type.GetProperties(flags).Select(p => p.Name).Order().SequenceEqual(new[] { "Prefix", "Uri" }), "All properties");
        Require(!type.GetFields(flags).Any(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly), "No exposed fields");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
