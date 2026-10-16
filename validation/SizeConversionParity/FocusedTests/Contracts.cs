using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Converters;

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
        string? output = Environment.GetEnvironmentVariable("SIZE_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        Require(failures.Count == 0, string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("SIZE_CONVERSION_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(SizeConverter).Assembly, typeof(System.Windows.Markup.ValueSerializer).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
    }

    [Test]
    public void ConversionContractHasCanonicalFlagsNamesAndObliviousNullability()
    {
        var nullability = new NullabilityInfoContext();
        foreach (var type in new[] { typeof(SizeConverter), typeof(SizeValueSerializer) })
        {
            Require(type.IsPublic && type.IsClass && type.IsSealed == (type == typeof(SizeConverter)), "Type flags");
            Require(type.GetCustomAttributesData().Count == 0 && type.GetInterfaces().Length == 0, "Attributes and interfaces");
            Require(type.GetConstructors().Single().GetParameters().Length == 0, "Constructor");
            var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).ToArray();
            Require(methods.Length == 4, "Complete public/protected method count");
            foreach (var method in methods)
            {
                Require(method.IsPublic && method.IsVirtual && !method.IsFinal && method.GetCustomAttributesData().Count == 0, "Override flags and attributes");
                var names = method.Name switch { "CanConvertFrom" => new[] { "context", "sourceType" }, "CanConvertTo" => new[] { "context", "destinationType" }, "ConvertFrom" => new[] { "context", "culture", "value" }, "ConvertTo" => new[] { "context", "culture", "value", "destinationType" }, _ => new[] { "value", "context" } };
                Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names), "Parameter names");
                foreach (var parameter in method.GetParameters())
                {
                    Require(parameter.GetCustomAttributesData().Count == 0 && !parameter.IsOptional && !parameter.HasDefaultValue, "Parameter metadata");
                    if (!parameter.ParameterType.IsValueType) Require(nullability.Create(parameter).ReadState == NullabilityState.Unknown, "Oblivious NRT");
                }
            }
        }
        var attributes = typeof(Size).GetCustomAttributesData().Where(a => a.AttributeType.Name is "TypeConverterAttribute" or "ValueSerializerAttribute").ToArray();
        Require(attributes.Length == 2 && attributes.All(a => a.Constructor.GetParameters().Single().ParameterType == typeof(Type)), "Attribute constructor overloads");
        Require(attributes.Select(a => a.ConstructorArguments.Single().Value).Contains(typeof(SizeConverter)), "Converter attribute payload");
        Require(attributes.Select(a => a.ConstructorArguments.Single().Value).Contains(typeof(SizeValueSerializer)), "Serializer attribute payload");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
