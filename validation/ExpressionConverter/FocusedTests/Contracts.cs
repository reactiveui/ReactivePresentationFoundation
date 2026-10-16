using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalCallerRetainsEveryObservedResultAndException()
    {
        using var reflection = AssemblyLoadContext.GetLoadContext(typeof(Expression).Assembly)!.EnterContextualReflection();
        var actual = Calls.Observe();
        using var oracle = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")));
        var expected = oracle.RootElement.GetProperty("rows").Deserialize<List<Row>>()!;
        Require(actual.SequenceEqual(expected), "Unchanged canonical caller differs from official black-box observations.");
    }

    [Test]
    public void PublicDeclarationsAndObliviousNullabilityMatchReference()
    {
        var type = typeof(ExpressionConverter);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(TypeConverter), "Type shape");
        Require(type.GetConstructors().Single().GetParameters().Length == 0, "Constructor");
        Require(type.GetCustomAttributesData().Count == 0, "Type attributes");
        Require(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 4, "Method count");
        Require(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "Properties");
        Require(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "Fields");
        var signatures = new[]
        {
            ("CanConvertFrom", typeof(bool), new[] { typeof(ITypeDescriptorContext), typeof(Type) }, new[] { "context", "sourceType" }),
            ("CanConvertTo", typeof(bool), new[] { typeof(ITypeDescriptorContext), typeof(Type) }, new[] { "context", "destinationType" }),
            ("ConvertFrom", typeof(object), new[] { typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object) }, new[] { "context", "culture", "value" }),
            ("ConvertTo", typeof(object), new[] { typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object), typeof(Type) }, new[] { "context", "culture", "value", "destinationType" }),
        };
        foreach (var (name, result, types, names) in signatures)
        {
            var method = type.GetMethod(name, types)!;
            Require(method.IsPublic && method.IsVirtual && !method.IsFinal && method.ReturnType == result, name);
            Require(method.GetCustomAttributesData().Count == 0, name + " attributes");
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(names), name + " parameter names");
            Require(method.GetParameters().All(p => !p.IsOptional && !p.HasDefaultValue && p.GetCustomAttributesData().Count == 0 && new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown), name + " parameter metadata");
            if (result == typeof(object)) Require(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState == NullabilityState.Unknown, name + " return nullability");
        }
        var attribute = typeof(Expression).GetCustomAttribute<TypeConverterAttribute>(inherit: false)!;
        Require(attribute.ConverterTypeName == "System.Windows.ExpressionConverter", "Expression converter attribute string");
        Require(TypeDescriptor.GetConverter(typeof(Expression)).GetType() == type, "Expression converter discovery");
        var facade = System.Reflection.Assembly.Load("WindowsBase");
        Require(facade.GetType(type.FullName!, throwOnError: true) == type, "Canonical facade forwarding");
    }

    [Test]
    public void SubclassesKeepVirtualDispatchAndInheritedConvenienceOverloads()
    {
        TypeConverter converter = new DerivedConverter();
        Require(!converter.CanConvertFrom(typeof(string)) && !converter.CanConvertTo(typeof(string)), "Capabilities");
        try { converter.ConvertFromString("text"); throw new InvalidOperationException("Conversion unexpectedly succeeded."); }
        catch (NotSupportedException ex) { Require(ex.Message == "DerivedConverter cannot convert from System.String.", "Derived exception identity"); }
        try { converter.ConvertToString("text"); throw new InvalidOperationException("Conversion unexpectedly succeeded."); }
        catch (NotSupportedException ex) { Require(ex.Message == "'DerivedConverter' is unable to convert 'System.String' to 'System.String'.", "Derived destination exception"); }
    }

    [Test]
    public void LoadedRuntimeMatchesIndependentPrelaunchPins()
    {
        var evidencePath = Environment.GetEnvironmentVariable("EXPRESSION_CONVERTER_PINS") ?? throw new InvalidOperationException("Independent prelaunch pins required.");
        using var pins = JsonDocument.Parse(File.ReadAllText(evidencePath));
        var assembly = typeof(ExpressionConverter).Assembly;
        Require(assembly.Location == pins.RootElement.GetProperty("runtimePath").GetString(), "Runtime path");
        Require(assembly.ManifestModule.ModuleVersionId.ToString() == pins.RootElement.GetProperty("mvid").GetString(), "Runtime MVID");
        Require(typeof(Calls).Assembly.ManifestModule.ModuleVersionId.ToString() == pins.RootElement.GetProperty("callerMvid").GetString(), "Canonical caller MVID");
        Require(typeof(Calls).Assembly.Location == Path.Combine(AppContext.BaseDirectory, "ExpressionConverter.Genuine.dll"), "Canonical caller path");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { path = assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, loadedSha256 = Hash(assembly.Location), callerSha256 = Hash(typeof(Calls).Assembly.Location) }));
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
    private sealed class DerivedConverter : ExpressionConverter;
}
