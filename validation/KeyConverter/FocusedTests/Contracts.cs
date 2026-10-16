using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Input;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedCallerRetainsEveryObservedResultAndException()
    {
        using var reflection = AssemblyLoadContext.GetLoadContext(typeof(Key).Assembly)!.EnterContextualReflection();
        var actual = Calls.Observe();
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")));
        var expected = oracle.RootElement.GetProperty("rows").Deserialize<List<Row>>()!;
        for (var i = 0; i < expected.Count; i++) Require(actual[i] == expected[i], expected[i].Name + ": " + actual[i]);
        Require(actual.Count == expected.Count, "Row count");
    }

    [Test]
    public void CanonicalDeclarationsDiscoveryAndObliviousNullabilityArePreserved()
    {
        var type = typeof(KeyConverter);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(TypeConverter), "Type shape");
        Require(type.GetConstructors().Single().GetParameters().Length == 0, "Constructor");
        Require(type.GetCustomAttributesData().Count == 0, "Type attributes");
        Require(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 4, "Method count");
        var signatures = new[]
        {
            ("CanConvertFrom", typeof(bool), new[] { typeof(ITypeDescriptorContext), typeof(Type) }, new[] { "context", "sourceType" }),
            ("CanConvertTo", typeof(bool), new[] { typeof(ITypeDescriptorContext), typeof(Type) }, new[] { "context", "destinationType" }),
            ("ConvertFrom", typeof(object), new[] { typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object) }, new[] { "context", "culture", "source" }),
            ("ConvertTo", typeof(object), new[] { typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object), typeof(Type) }, new[] { "context", "culture", "value", "destinationType" }),
        };
        foreach (var (name, result, types, names) in signatures)
        {
            var method = type.GetMethod(name, types)!;
            Require(method.IsPublic && method.IsVirtual && !method.IsFinal && method.ReturnType == result, name);
            Require(method.GetCustomAttributesData().Count == 0, name + " attributes");
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names), name + " parameter names");
            Require(method.GetParameters().All(p => !p.IsOptional && !p.HasDefaultValue && p.GetCustomAttributesData().Count == 0 && new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown), name + " parameter metadata");
        }
        Require(typeof(Key).Assembly == type.Assembly && Enum.GetUnderlyingType(typeof(Key)) == typeof(int), "Canonical Key owner and storage");
        Require(!typeof(Key).IsDefined(typeof(FlagsAttribute), false), "Key has no Flags attribute");
        var attributes = typeof(Key).GetCustomAttributesData();
        Require(attributes.Count == 2 && attributes.All(a => a.Constructor.GetParameters().Single().ParameterType == typeof(Type)), "Type attribute constructors");
        Require(typeof(Key).GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName.StartsWith("System.Windows.Input.KeyConverter, RPF.WindowsBase", StringComparison.Ordinal), "Converter attribute");
        Require(TypeDescriptor.GetConverter(typeof(Key)).GetType() == type, "Converter discovery");
        Require(typeof(Key).GetCustomAttribute<System.Windows.Markup.ValueSerializerAttribute>()!.ValueSerializerType == typeof(KeyValueSerializer), "Serializer discovery attribute");
        var facade = System.Reflection.Assembly.Load("WindowsBase");
        Require(facade.GetType(type.FullName!, true) == type && facade.GetType(typeof(Key).FullName!, true) == typeof(Key) && facade.GetType(typeof(KeyValueSerializer).FullName!, true) == typeof(KeyValueSerializer), "Facade forwarding");
    }

    [Test]
    public void ConsumerConfigurationRoundtripsWithContextSensitiveSerialization()
    {
        TypeConverter converter = new DerivedConverter();
        Require((Key)converter.ConvertFromInvariantString(" Ctrl ")! == Key.LeftCtrl, "Alias configuration parse");
        Require(converter.ConvertToInvariantString(Key.D9) == "9", "Digit serialization");
        Require(converter.ConvertToInvariantString(Key.Back) == "Backspace", "Backspace serialization");
        Require(!converter.CanConvertTo(typeof(string)), "Context required for capability");
        Require(converter.CanConvertTo(new ValueContext(Key.A), typeof(string)), "Valid context");
        Require(!converter.CanConvertTo(new ValueContext((Key)173), typeof(string)), "Invalid context");
        System.Windows.Markup.ValueSerializer serializer = new KeyValueSerializer();
        Require((Key)serializer.ConvertFromString("pgup", null)! == Key.PageUp, "Serializer delegates aliases");
        Require(serializer.ConvertToString(Key.Escape, null) == "Esc", "Serializer delegates canonical formatting");
        Require(!serializer.CanConvertToString(Key.DeadCharProcessed, null) && converter.ConvertToInvariantString(Key.DeadCharProcessed) == "DeadCharProcessed", "Serializer capability upper bound differs from direct converter");
        try { converter.ConvertFrom(1); throw new InvalidOperationException("Unexpected conversion"); }
        catch (NotSupportedException ex) { Require(ex.Message == "DerivedConverter cannot convert from System.Int32.", "Derived exception identity"); }
    }

    [Test]
    public void LoadedRuntimeMatchesIndependentPrelaunchPins()
    {
        var evidencePath = Environment.GetEnvironmentVariable("KEY_CONVERTER_PINS") ?? throw new InvalidOperationException("Independent prelaunch pins required.");
        using var pins = JsonDocument.Parse(File.ReadAllText(evidencePath));
        var assembly = typeof(KeyConverter).Assembly;
        Require(assembly.Location == pins.RootElement.GetProperty("runtimePath").GetString(), "Runtime path");
        Require(assembly.ManifestModule.ModuleVersionId.ToString() == pins.RootElement.GetProperty("mvid").GetString(), "Runtime MVID");
        Require(typeof(Calls).Assembly.ManifestModule.ModuleVersionId.ToString() == pins.RootElement.GetProperty("callerMvid").GetString(), "Canonical caller MVID");
        Require(typeof(Calls).Assembly.Location == Path.Combine(AppContext.BaseDirectory, "KeyConverter.Genuine.dll"), "Canonical caller path");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, loadedSha256 = Hash(assembly.Location), callerSha256 = Hash(typeof(Calls).Assembly.Location) }));
    }
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
    private sealed class DerivedConverter : KeyConverter;
}
