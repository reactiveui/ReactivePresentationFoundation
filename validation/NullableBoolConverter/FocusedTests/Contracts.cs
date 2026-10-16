using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesAllGenuinePublicObservations()
    {
        var actual = Calls.Observe();
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")));
        var expected = oracle.RootElement.GetProperty("rows").Deserialize<List<Row>>()!;
        Require(actual.Count == expected.Count, "Observation row count");
        for (int i = 0; i < actual.Count; i++) Require(actual[i] == expected[i], "Canonical caller observation " + expected[i].Name + ": " + actual[i]);
    }

    [Test]
    public void StandardValueCollectionSupportsInheritedAndPropertyConsumers()
    {
        TypeConverter converter = new NullableBoolConverter();
        Require(converter.GetStandardValuesSupported() && converter.GetStandardValuesExclusive(), "Inherited convenience methods");
        var values = converter.GetStandardValues()!;
        var copy = new object?[3];
        values.CopyTo(copy, 0);
        Require(copy.SequenceEqual(new object?[] { true, false, null }), "Standard value ordering");
        var host = new Host();
        var property = TypeDescriptor.GetProperties(host)[nameof(Host.Value)]!;
        foreach (var value in copy)
        {
            property.SetValue(host, property.Converter.ConvertFrom(null, System.Globalization.CultureInfo.InvariantCulture, value!));
            Require(Equals(property.GetValue(host), value), "Property conversion roundtrip");
        }
        Require(new Derived().GetStandardValuesSupported(null) == false, "Derived virtual support override");
        Require(new Derived().GetStandardValuesExclusive(null) == false, "Derived virtual exclusive override");
        Require(new Derived().GetStandardValues(null).Count == 1, "Derived virtual values override");
    }

    [Test]
    public void PublicContractAndNullabilityMatchCanonicalDeclarations()
    {
        var type = typeof(NullableBoolConverter);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(NullableConverter), "Type declaration");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "Type attributes/interfaces");
        Require(type.GetConstructors().Single().GetParameters().Length == 0, "Constructor");
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(methods.Length == 3, "Method count");
        foreach (var method in methods)
        {
            Require(method.IsVirtual && !method.IsFinal && method.GetBaseDefinition().DeclaringType == typeof(TypeConverter), method.Name + " dispatch");
            var parameter = method.GetParameters().Single();
            Require(parameter.Name == "context" && parameter.ParameterType == typeof(ITypeDescriptorContext), method.Name + " parameter");
            Require(!parameter.IsOptional && !parameter.HasDefaultValue && parameter.GetCustomAttributesData().Count == 0, method.Name + " parameter metadata");
            Require(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, method.Name + " parameter NRT");
            Require(method.GetCustomAttributesData().Count == 0, method.Name + " attributes");
            if (method.Name == nameof(TypeConverter.GetStandardValues)) Require(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState == NullabilityState.Unknown, "Collection return NRT");
        }
    }

    [Test]
    public void LoadedProductAndCanonicalCallerMatchImmutablePrelaunchManifest()
    {
        string manifestPath = Environment.GetEnvironmentVariable("NULLABLE_BOOL_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        foreach (var assembly in new[] { typeof(NullableBoolConverter).Assembly, typeof(Calls).Assembly })
        {
            var row = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == row.GetProperty("runtime").GetString(), "Runtime loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == row.GetProperty("mvid").GetString(), "Runtime loaded MVID");
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class Derived : NullableBoolConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => false;
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => false;
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) => new(new object[] { "derived" });
    }
}
