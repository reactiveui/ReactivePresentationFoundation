using System.Reflection;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesGenuinePublicManagedObservations()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "genuine-observations.txt");
        string[] expected = JsonSerializer.Deserialize<string[]>(File.ReadLines(path).Last())!;
        string[] actual = Calls.Observe();
        Require(actual.Length == expected.Length, "All genuine rows retained");
        for (int i = 0; i < expected.Length; i++)
        {
            if (expected[i].StartsWith("resource-dictionary=", StringComparison.Ordinal))
            {
                Require(expected[i] == "resource-dictionary=!System.TypeInitializationException||The type initializer for 'System.Windows.ResourceDictionary' threw an exception.", "Retained official Linux ResourceDictionary blocker");
            }
            else Require(actual[i] == expected[i], $"Public oracle row {i}: expected {expected[i]}, actual {actual[i]}");
        }
    }

    [Test]
    public void ActualResourceDictionaryConsumerIntegrationIsSupplementary()
    {
        Require(Calls.Observe().Single(row => row.StartsWith("resource-dictionary=", StringComparison.Ordinal)) == "resource-dictionary=found", "Actual ResourceDictionary integration only; genuine Linux runtime initialization is blocked");
    }

    [Test]
    public void CompleteCanonicalDeclaredContractMatches()
    {
        Type type = typeof(DataTemplateKey);
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit), "Exact public unsealed flags");
        Require(type.BaseType == typeof(TemplateKey), "Canonical base");
        Require(type.GetInterfaces().SequenceEqual(new[] { typeof(System.ComponentModel.ISupportInitialize) }), "Canonical inherited interface");
        Require(type.GetCustomAttributesData().Count == 0, "No declared custom attributes");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var members = type.GetMembers(flags);
        Require(members.Length == 2 && members.All(member => member is ConstructorInfo), "Only the two canonical declared constructors");
        var constructors = type.GetConstructors(flags).OrderBy(constructor => constructor.GetParameters().Length).ToArray();
        foreach (var constructor in constructors)
        {
            Require(constructor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Exact constructor flags");
            Require(constructor.GetMethodImplementationFlags() == MethodImplAttributes.IL && constructor.CallingConvention == (CallingConventions.Standard | CallingConventions.HasThis), "Constructor IL and calling convention");
            Require(constructor.GetCustomAttributesData().Count == 0, "No constructor custom attributes");
        }
        Require(constructors[0].GetParameters().Length == 0, "Public default constructor");
        var parameter = constructors[1].GetParameters().Single();
        Require(parameter.Name == "dataType" && parameter.ParameterType == typeof(object), "Canonical constructor parameter");
        Require(parameter.Attributes == ParameterAttributes.None && !parameter.HasDefaultValue && !parameter.IsOptional, "Parameter flags/default");
        Require(parameter.GetCustomAttributesData().Count == 0 && parameter.GetRequiredCustomModifiers().Length == 0 && parameter.GetOptionalCustomModifiers().Length == 0, "Parameter attributes/modifiers");
        var nullable = new NullabilityInfoContext().Create(parameter);
        Require(nullable.ReadState == NullabilityState.Unknown && nullable.WriteState == NullabilityState.Unknown, "Canonical oblivious NRT");
    }

    [Test]
    public void LoadedActualAssembliesMatchIndependentPrelaunchPathsAndMvids()
    {
        string path = Environment.GetEnvironmentVariable("DATA_TEMPLATE_KEY_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var assembly in new[] { typeof(DataTemplateKey).Assembly, typeof(TemplateKey).Assembly, typeof(ResourceKey).Assembly, typeof(System.Windows.Markup.MarkupExtension).Assembly, typeof(Calls).Assembly })
        {
            var row = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(row => Path.GetFileName(row.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == row.GetProperty("runtime").GetString(), "Loaded runtime path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == row.GetProperty("mvid").GetString(), "Loaded runtime MVID");
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
