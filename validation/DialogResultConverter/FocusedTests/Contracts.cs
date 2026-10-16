using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerMatchesEveryGenuinePublicObservation()
    {
        var actual = Calls.Observe();
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")));
        var expected = oracle.RootElement.GetProperty("rows").Deserialize<List<Row>>()!;
        Require(actual.Count == expected.Count, "Observation row count");
        for (int i = 0; i < actual.Count; i++) Require(actual[i] == expected[i], "Canonical caller observation " + expected[i].Name + ": " + actual[i]);
    }

    [Test]
    public void PropertyConsumerRejectsMarkupAndPreservesValue()
    {
        var host = new Host { Value = true };
        var property = TypeDescriptor.GetProperties(host)[nameof(Host.Value)]!;
        Require(property.Converter is DialogResultConverter, "Converter discovery");
        Require(!property.Converter.CanConvertFrom(typeof(string)) && !property.Converter.CanConvertTo(typeof(string)), "Capabilities");
        Reject(() => property.SetValue(host, property.Converter.ConvertFromString("false")));
        Reject(() => property.Converter.ConvertToInvariantString(property.GetValue(host)));
        Require(host.Value == true, "Failed conversion must preserve property value");
        TypeConverter derived = new Derived();
        Require(derived.CanConvertFrom(typeof(string)) && derived.CanConvertTo(typeof(string)), "Inherited convenience virtual dispatch");
        Require(Equals(derived.ConvertFromString("value"), "from") && derived.ConvertToString(true) == "to", "Derived virtual conversion dispatch");
    }

    [Test]
    public void NullBoundariesRejectBeforeInspectingInputs()
    {
        TypeConverter converter = new DialogResultConverter();
        var context = new HostileContext();
        Require(!converter.CanConvertFrom(context, null!) && !converter.CanConvertTo(context, null), "Null type support");
        Reject(() => converter.ConvertFrom(context, null, null!));
        Reject(() => converter.ConvertTo(context, null, new HostileValue(), null!));
        Require(!converter.IsValid(context, true), "Inherited validation");
        Require(!converter.GetStandardValuesSupported() && converter.GetStandardValues() is null, "Inherited standard values");
    }

    [Test]
    public void PublicContractMatchesCanonicalMetadataAndObliviousNullability()
    {
        var type = typeof(DialogResultConverter);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(TypeConverter), "Declaration");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "Type metadata");
        Require(type.GetConstructors().Single().GetParameters().Length == 0, "Constructor");
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).ToArray();
        Require(methods.Length == 4, "Public/protected method count");
        var names = new Dictionary<string, string[]> { ["CanConvertFrom"] = ["typeDescriptorContext", "sourceType"], ["CanConvertTo"] = ["typeDescriptorContext", "destinationType"], ["ConvertFrom"] = ["typeDescriptorContext", "cultureInfo", "source"], ["ConvertTo"] = ["typeDescriptorContext", "cultureInfo", "value", "destinationType"] };
        foreach (var method in methods)
        {
            Require(method.IsPublic && method.IsVirtual && !method.IsFinal && method.GetBaseDefinition().DeclaringType == typeof(TypeConverter), method.Name + " dispatch");
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names[method.Name]), method.Name + " names");
            Require(method.GetCustomAttributesData().Count == 0, method.Name + " attributes");
            foreach (var p in method.GetParameters())
            {
                Require(!p.HasDefaultValue && !p.IsOptional && p.GetCustomAttributesData().Count == 0, "Parameter metadata");
                Require(new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown, "Canonical oblivious NRT");
            }
            if (method.ReturnType == typeof(object)) Require(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState == NullabilityState.Unknown, "Return NRT");
        }
    }

    [Test]
    public void LoadedActorAndCanonicalCallerMatchIndependentPrelaunchPins()
    {
        string path = Environment.GetEnvironmentVariable("DIALOG_RESULT_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var assembly in new[] { typeof(DialogResultConverter).Assembly, typeof(Calls).Assembly })
        {
            var binding = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Runtime loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Runtime loaded MVID");
        }
    }
    private static void Reject(Action action) { try { action(); } catch (InvalidOperationException ex) { Require(ex.Message == "DialogResult property cannot be set in markup or serialized to string.", "Exception message"); return; } throw new InvalidOperationException("Expected conversion rejection."); }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class Derived : DialogResultConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => true;
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => true;
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => "from";
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => "to";
    }
}
