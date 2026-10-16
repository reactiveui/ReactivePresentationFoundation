using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuineObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")))!;
        var actual = Calls.Run();
        Require(expected.Length == actual.Length, "Complete genuine row count");
        string? output = Environment.GetEnvironmentVariable("TEMPLATE_CONVERTER_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        var failures = expected.Zip(actual).Where(pair => pair.First != pair.Second).Select(pair => "Expected " + pair.First + "\nActual " + pair.Second);
        Require(expected.SequenceEqual(actual), string.Join("\n", failures));
    }

    [Test]
    public void LoadedActorAndCallerMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("TEMPLATE_CONVERTER_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required")));
        foreach (var assembly in new[] { typeof(TemplateKeyConverter).Assembly, typeof(System.Windows.Media.Visual).Assembly, typeof(System.Windows.DependencyObject).Assembly, typeof(System.Windows.Markup.MarkupExtension).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID");
        }
    }

    [Test]
    public void PublicProtectedMetadataAndTypeConverterDiscoveryMatchCanonical()
    {
        var type = typeof(TemplateKeyConverter);
        Require(type.IsPublic && type.IsClass && type.IsSealed && !type.IsAbstract && type.BaseType == typeof(TypeConverter), "Canonical class shape");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "No interfaces or attributes");
        Require(type.GetConstructors().Single().GetParameters().Length == 0, "Public parameterless constructor");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(flags).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).OrderBy(m => m.Name).ToArray();
        Require(methods.Select(m => m.Name).SequenceEqual(new[] { "CanConvertFrom", "CanConvertTo", "ConvertFrom", "ConvertTo" }), "All declared public/protected methods");
        var nullable = new NullabilityInfoContext();
        foreach (var method in methods)
        {
            Require(method.IsPublic && method.IsVirtual && !method.IsFinal && !method.IsStatic && method.GetBaseDefinition().DeclaringType == typeof(TypeConverter), "Override flags");
            Require(method.GetCustomAttributesData().Count == 0, "Method attributes");
            var names = method.Name switch { "CanConvertFrom" => new[] { "context", "sourceType" }, "CanConvertTo" => new[] { "context", "destinationType" }, "ConvertFrom" => new[] { "context", "culture", "source" }, _ => new[] { "context", "culture", "value", "destinationType" } };
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names), "Parameter names");
            foreach (var parameter in method.GetParameters().Append(method.ReturnParameter))
            {
                Require(parameter.GetCustomAttributesData().Count == 0 && !parameter.IsOptional && !parameter.HasDefaultValue, "Parameter metadata");
                if (!parameter.ParameterType.IsValueType) Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "Oblivious NRT");
            }
        }
        Require(type.GetProperties(flags).Length == 0 && !type.GetFields(flags).Any(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly), "No additional public/protected surface");
        var attribute = typeof(System.Windows.TemplateKey).GetCustomAttributesData().Single(a => a.AttributeType == typeof(TypeConverterAttribute));
        Require(attribute.Constructor.GetParameters().Single().ParameterType == typeof(Type), "TypeConverter attribute constructor overload");
        Require(attribute.ConstructorArguments.Single().Value is Type converter && converter == type, "Canonical converter type payload");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
