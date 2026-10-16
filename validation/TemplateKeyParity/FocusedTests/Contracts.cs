using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void FrozenCanonicalTypedCallerMatchesEveryGenuineRuntimeObservation()
    {
        var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "genuine-expected.json")))!;
        var actual = Calls.Observe();
        Require(actual.Length == expected.Length, "No dropped oracle rows");
        for (int index = 0; index < expected.Length; index++)
        {
            Require(actual[index] == expected[index], $"Oracle row {index}: expected {expected[index]}; actual {actual[index]}");
        }
    }

    [Test]
    public void ProtectedEnumAndInitializationContractAreCanonical()
    {
        var type = typeof(TemplateKey);
        Require(type.IsPublic && type.IsAbstract && !type.IsSealed && type.BaseType == typeof(ResourceKey), "Type hierarchy");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "Type flags");
        Require(type.GetInterfaces().SequenceEqual(new[] { typeof(ISupportInitialize) }), "Initialization interface");
        var nested = type.GetNestedType("TemplateType", BindingFlags.NonPublic)!;
        Require(nested.IsNestedFamily && nested.IsEnum && Enum.GetUnderlyingType(nested) == typeof(int), "Protected enum");
        Require(Enum.GetNames(nested).SequenceEqual(new[] { "DataTemplate", "TableTemplate" }), "Enum names");
        Require(Enum.GetValues(nested).Cast<object>().Select(Convert.ToInt32).SequenceEqual(new[] { 0, 1 }), "Enum values");
        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 2 && constructors.All(c => c.IsFamily), "Protected constructors");
        Require(constructors[0].GetParameters().Select(p => p.Name).SequenceEqual(new[] { "templateType" }), "Single argument constructor");
        Require(constructors[1].GetParameters().Select(p => p.Name).SequenceEqual(new[] { "templateType", "dataType" }), "Data type constructor");
        var attribute = type.GetCustomAttributesData().Single();
        Require(attribute.AttributeType == typeof(TypeConverterAttribute) && attribute.Constructor.GetParameters().Single().ParameterType == typeof(Type), "Converter attribute constructor");
        Require(((Type)attribute.ConstructorArguments.Single().Value!).FullName == "System.Windows.Markup.TemplateKeyConverter", "Converter metadata dependency; behavior covered separately");
        Require(new NullabilityInfoContext().Create(type.GetProperty("DataType")!).ReadState == NullabilityState.Unknown, "Oblivious data type");
        Require(type.GetMethod("Equals", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetParameters().Single().Name == "o", "Canonical Equals parameter");
        var map = type.GetInterfaceMap(typeof(ISupportInitialize));
        Require(map.TargetMethods.All(m => m.IsPrivate && m.IsFinal && m.IsVirtual), "Explicit initialization methods");
    }

    [Test]
    public void LoadedProductAndCanonicalCallerMatchImmutablePrelaunchManifest()
    {
        _ = Calls.Observe();
        string path = Environment.GetEnvironmentVariable("TEMPLATE_KEY_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().Where(r => r.GetProperty("mvid").ValueKind != JsonValueKind.Null).ToArray();
        var names = bindings.Select(r => Path.GetFileNameWithoutExtension(r.GetProperty("runtime").GetString())).ToHashSet(StringComparer.OrdinalIgnoreCase);
        names.UnionWith(new[] { "PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml" });
        var assemblies = new[] { typeof(TemplateKey).Assembly, typeof(Calls).Assembly }
            .Concat(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && names.Contains(a.GetName().Name)))
            .Distinct().ToArray();
        foreach (var assembly in assemblies)
        {
            var row = bindings.Single(r => Path.GetFileNameWithoutExtension(r.GetProperty("runtime").GetString()) == assembly.GetName().Name);
            Require(assembly.Location == row.GetProperty("runtime").GetString(), "Runtime loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == row.GetProperty("mvid").GetString(), "Runtime loaded MVID");
        }
        File.WriteAllText(path + ".loaded.json", JsonSerializer.Serialize(assemblies.Select(a => new { name = a.GetName().Name, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }), new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
