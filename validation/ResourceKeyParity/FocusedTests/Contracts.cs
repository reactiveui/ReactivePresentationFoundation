using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalTypedPublicSubclassMatchesGenuineOfficialObservations()
    {
        var observation = Calls.Observe();
        Require(observation.Same, "ProvideValue returns the exact key instance for null and throwing providers");
        Require(!observation.AssemblyWasRead, "ProvideValue does not evaluate the abstract Assembly getter");
        Require(observation.ProviderError is null, "ProvideValue does not query the provider");
    }

    [Test]
    public void CompletePublicProtectedDeclarationMatchesCanonicalContract()
    {
        var type = typeof(ResourceKey);
        Require(type.IsPublic && type.IsAbstract && !type.IsSealed && type.BaseType == typeof(System.Windows.Markup.MarkupExtension), "Type flags and base type");
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "Exact type attribute flags");
        Require(type.GetInterfaces().Length == 0, "Type interfaces");
        var typeAttribute = type.GetCustomAttributesData().Single();
        Require(typeAttribute.AttributeType == typeof(System.Windows.Markup.MarkupExtensionReturnTypeAttribute), "Canonical type attribute");
        Require(typeAttribute.Constructor.ToString() == "Void .ctor(System.Type)" && typeAttribute.ConstructorArguments.Single().ArgumentType == typeof(Type) && Equals(typeAttribute.ConstructorArguments.Single().Value, type), "Constructor-aware type attribute payload");
        Require(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "No declared fields");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 1 && constructors[0].IsFamily && constructors[0].GetParameters().Length == 0, "Protected parameterless constructor");
        Require(constructors[0].Attributes == (MethodAttributes.Family | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "Exact constructor flags");
        Require(constructors[0].GetCustomAttributesData().Count == 0, "Constructor attributes");
        var assembly = type.GetProperty(nameof(ResourceKey.Assembly), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        Require(assembly.PropertyType == typeof(Assembly) && assembly.GetMethod!.IsPublic && assembly.GetMethod.IsAbstract && assembly.SetMethod is null, "Assembly getter");
        var assemblyGetter = assembly.GetMethod!;
        Require(assembly.GetCustomAttributesData().Count == 0 && assemblyGetter.GetCustomAttributesData().Count == 0, "Assembly/property getter attributes");
        Require(new NullabilityInfoContext().Create(assembly).ReadState == NullabilityState.Unknown, "Assembly property nullability");
        Require(new NullabilityInfoContext().Create(assemblyGetter.ReturnParameter).ReadState == NullabilityState.Unknown, "Assembly getter return nullability");
        var method = type.GetMethod(nameof(ResourceKey.ProvideValue), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        Require(method.IsVirtual && !method.IsAbstract && !method.IsFinal && method.ReturnType == typeof(object), "ProvideValue override flags and return type");
        Require(method.GetBaseDefinition().DeclaringType == typeof(System.Windows.Markup.MarkupExtension), "ProvideValue override base definition");
        Require(method.GetCustomAttributesData().Count == 0, "ProvideValue attributes");
        Require(method.ReturnParameter.GetCustomAttributesData().Count == 0, "ProvideValue return parameter attributes");
        var parameter = method.GetParameters().Single();
        Require(parameter.Name == "serviceProvider" && parameter.ParameterType == typeof(IServiceProvider), "ProvideValue parameter metadata");
        Require(!parameter.IsOptional && !parameter.HasDefaultValue && parameter.GetCustomAttributesData().Count == 0, "ProvideValue parameter modifiers/attributes");
        Require(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, "ProvideValue parameter nullability");
        Require(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState == NullabilityState.Unknown, "ProvideValue return nullability");
        var declared = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(member => member.MemberType + ":" + member.Name).Order(StringComparer.Ordinal).ToArray();
        Require(declared.SequenceEqual(new[] { "Constructor:.ctor", "Method:ProvideValue", "Method:get_Assembly", "Property:Assembly" }.Order(StringComparer.Ordinal)), "Complete declared member set");
    }

    [Test]
    public void LoadedProductAndCanonicalCallerMatchImmutablePrelaunchManifest()
    {
        string manifestPath = Environment.GetEnvironmentVariable("RESOURCE_KEY_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        foreach (var assembly in new[] { typeof(ResourceKey).Assembly, typeof(Calls).Assembly })
        {
            var row = manifest.RootElement.GetProperty("bindings").EnumerateArray().Single(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == row.GetProperty("runtime").GetString(), "Runtime loaded path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == row.GetProperty("mvid").GetString(), "Runtime loaded MVID");
        }
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
