using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xaml;

namespace XamlObjectEventArgsTests;

public sealed class Contracts
{
    [Test]
    public Task RuntimeUsesSelectedActualAssembly()
    {
        var actorPath = Environment.GetEnvironmentVariable("XAML_OBJECT_EVENT_ARGS_ACTOR")
            ?? Path.GetFullPath("src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll");
        using var stream = File.OpenRead(actorPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var expectedMvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        var actual = typeof(XamlObjectEventArgs).Assembly;
        var expectedPath = Path.Combine(AppContext.BaseDirectory, "System.Xaml.dll");
        Require(Path.GetFullPath(actual.Location) == Path.GetFullPath(expectedPath));
        Require(actual.ManifestModule.ModuleVersionId == expectedMvid);
        var record = Environment.GetEnvironmentVariable("XAML_OBJECT_EVENT_ARGS_RUNTIME_RECORD");
        if (record is not null)
        {
            File.WriteAllText(record, JsonSerializer.Serialize(new { actorPath, runtimePath = actual.Location, actorMvid = expectedMvid, runtimeMvid = actual.ManifestModule.ModuleVersionId }, new JsonSerializerOptions { WriteIndented = true }));
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task NullInstanceIsRejected()
    {
        try
        {
            _ = new XamlObjectEventArgs(null);
            throw new InvalidOperationException("Null instance accepted.");
        }
        catch (ArgumentNullException error)
        {
            Require(error.ParamName == "instance");
            Require(error.Message == "Value cannot be null. (Parameter 'instance')");
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task DefaultsAndExactReferenceRetention()
    {
        object[] instances = [new object(), "", "event instance", -1, 0, int.MinValue, int.MaxValue, new Uri("../item?x=1", UriKind.Relative), new Uri("https://example.test/item#fragment"), EventArgs.Empty, new int[] { 1, 2 }];
        foreach (var instance in instances)
        {
            var value = new XamlObjectEventArgs(instance);
            Require(ReferenceEquals(value.Instance, instance));
            Require(ReferenceEquals(value.Instance, value.Instance));
            Require(value.ElementLineNumber == 0 && value.ElementLinePosition == 0 && value.SourceBamlUri is null);
            EventArgs baseValue = value;
            Require(ReferenceEquals(baseValue, value));
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task MutableObjectAndIndependentEvents()
    {
        var instance = new List<int> { 1 };
        var first = new XamlObjectEventArgs(instance);
        var second = new XamlObjectEventArgs(instance);
        var other = new XamlObjectEventArgs(new List<int>());
        instance.Add(int.MinValue);
        Require(ReferenceEquals(first.Instance, second.Instance));
        Require(!ReferenceEquals(first, second) && !ReferenceEquals(first.Instance, other.Instance));
        Require(((List<int>)first.Instance).SequenceEqual([1, int.MinValue]));
        ((List<int>)second.Instance).Add(int.MaxValue);
        Require(instance.SequenceEqual([1, int.MinValue, int.MaxValue]));
        Require(first.ElementLineNumber == 0 && second.ElementLinePosition == 0 && other.SourceBamlUri is null);
        return Task.CompletedTask;
    }

    [Test]
    public Task InstanceLineInfoDoesNotChangeEventDefaults()
    {
        foreach (var available in new[] { false, true })
        foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var position in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            var instance = new LineInfoObject(available, line, position);
            var value = new XamlObjectEventArgs(instance);
            Require(ReferenceEquals(instance, value.Instance));
            Require(value.ElementLineNumber == 0 && value.ElementLinePosition == 0 && value.SourceBamlUri is null);
            Require(instance.Reads == 0);
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task InheritanceAndShadowProperties()
    {
        var instance = new object();
        var derived = new DerivedEventArgs(instance);
        XamlObjectEventArgs canonical = derived;
        Require(ReferenceEquals(canonical.Instance, instance));
        Require(canonical.ElementLineNumber == 0 && canonical.ElementLinePosition == 0 && canonical.SourceBamlUri is null);
        Require(derived.ElementLineNumber == int.MinValue && derived.ElementLinePosition == int.MaxValue && derived.SourceBamlUri.OriginalString == "shadow");
        return Task.CompletedTask;
    }

    [Test]
    public Task ExactPublicSurfaceAndEffectiveNullability()
    {
        var type = typeof(XamlObjectEventArgs);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed && type.BaseType == typeof(EventArgs));
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0);
        Require(type.GetFields(declared).Length == 0 && type.GetEvents(declared).Length == 0);
        var constructors = type.GetConstructors(declared);
        Require(constructors.Length == 1 && type.GetConstructor(Type.EmptyTypes) is null);
        var ctor = constructors.Single();
        Require(ctor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName));
        Require(ctor.GetCustomAttributesData().Count == 0);
        var parameter = ctor.GetParameters().Single();
        Require(parameter.Name == "instance" && parameter.ParameterType == typeof(object) && parameter.Attributes == ParameterAttributes.None && !parameter.HasDefaultValue);
        var nullable = new NullabilityInfoContext();
        Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown && nullable.Create(parameter).WriteState == NullabilityState.Unknown);
        Require(type.GetMethods(declared).Length == 4);
        var properties = type.GetProperties(declared).OrderBy(property => property.Name).ToArray();
        Require(properties.Select(property => property.Name).SequenceEqual(["ElementLineNumber", "ElementLinePosition", "Instance", "SourceBamlUri"]));
        foreach (var property in properties)
        {
            Require(property.Attributes == PropertyAttributes.None && property.GetCustomAttributesData().Count == 0 && property.GetIndexParameters().Length == 0);
            Require(!property.CanWrite && property.GetSetMethod(true) is null);
            var getter = property.GetMethod!;
            Require(getter.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName));
            Require(getter.GetParameters().Length == 0 && getter.GetCustomAttributesData().Count == 0 && getter.ReturnParameter.GetCustomAttributesData().Count == 0);
            Require(nullable.Create(property).ReadState == (property.PropertyType == typeof(int) ? NullabilityState.NotNull : NullabilityState.Unknown));
            Require(nullable.Create(property).WriteState == NullabilityState.Unknown);
        }

        Require(properties[0].PropertyType == typeof(int) && properties[1].PropertyType == typeof(int) && properties[2].PropertyType == typeof(object) && properties[3].PropertyType == typeof(Uri));
        return Task.CompletedTask;
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("XamlObjectEventArgs contract mismatch.");
        }
    }

    private sealed class DerivedEventArgs(object instance) : XamlObjectEventArgs(instance)
    {
        public new int ElementLineNumber => int.MinValue;

        public new int ElementLinePosition => int.MaxValue;

        public new Uri SourceBamlUri => new("shadow", UriKind.Relative);
    }
}
