using System.Reflection;
using System.Text.Json;
using System.Xaml;

namespace RPF.System.Xaml.FocusedTests;

public sealed class Contracts
{
    [Test]
    public Task DefaultsAndIndependentInstances()
    {
        GuardActor(nameof(DefaultsAndIndependentInstances));
        var first = new XamlXmlWriterSettings();
        var second = new XamlXmlWriterSettings();
        Require(!first.AssumeValidInput && !first.CloseOutput, "Both settings default to false.");
        first.AssumeValidInput = true;
        first.CloseOutput = true;
        Require(first.AssumeValidInput && first.CloseOutput, "Both settings retain true.");
        Require(!second.AssumeValidInput && !second.CloseOutput, "Mutations belong to one instance.");
        var fresh = new XamlXmlWriterSettings();
        Require(!fresh.AssumeValidInput && !fresh.CloseOutput && !ReferenceEquals(first, fresh), "A later construction has independent defaults.");
        return Task.CompletedTask;
    }

    [Test]
    public Task IndependentMutationAndReset()
    {
        GuardActor(nameof(IndependentMutationAndReset));
        var settings = new XamlXmlWriterSettings();
        foreach (var assumeValidInput in new[] { false, true, false })
        {
            foreach (var closeOutput in new[] { false, true, false })
            {
                settings.AssumeValidInput = assumeValidInput;
                settings.CloseOutput = closeOutput;
                Require(settings.AssumeValidInput == assumeValidInput && settings.CloseOutput == closeOutput, "Every combination and reset is retained independently.");
                settings.CloseOutput = !closeOutput;
                Require(settings.AssumeValidInput == assumeValidInput, "Changing CloseOutput preserves AssumeValidInput.");
                settings.AssumeValidInput = !assumeValidInput;
                Require(settings.CloseOutput == !closeOutput, "Changing AssumeValidInput preserves CloseOutput.");
            }
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task InheritanceAndBaseCopy()
    {
        GuardActor(nameof(InheritanceAndBaseCopy));
        var settings = new DerivedSettings { AssumeValidInput = true, CloseOutput = true, Marker = "retained" };
        XamlWriterSettings baseReference = settings;
        XamlXmlWriterSettings xmlReference = settings;
        Require(ReferenceEquals(settings, baseReference) && xmlReference.AssumeValidInput && xmlReference.CloseOutput, "Derived settings retain properties through base references.");
        var baseCopy = new XamlWriterSettings(settings);
        Require(baseCopy.GetType() == typeof(XamlWriterSettings) && !ReferenceEquals(settings, baseCopy), "The inherited base copy API creates base settings.");
        Require(new XamlWriterSettings(null!).GetType() == typeof(XamlWriterSettings), "The base copy accepts null.");
        xmlReference.AssumeValidInput = false;
        xmlReference.CloseOutput = false;
        Require(!settings.AssumeValidInput && !settings.CloseOutput && settings.Marker == "retained", "Inherited properties mutate the derived object without touching derived state.");
        return Task.CompletedTask;
    }

    [Test]
    public Task CopiesPreserveValuesAndDiscardDerivedState()
    {
        GuardActor(nameof(CopiesPreserveValuesAndDiscardDerivedState));
        var defaults = new XamlXmlWriterSettings();
        var defaultCopy = defaults.Copy();
        Require(!ReferenceEquals(defaults, defaultCopy) && !defaultCopy.AssumeValidInput && !defaultCopy.CloseOutput, "A default copy is distinct and retains defaults.");
        foreach (var assumeValidInput in new[] { false, true })
        {
            foreach (var closeOutput in new[] { false, true })
            {
                var source = new DerivedSettings { AssumeValidInput = assumeValidInput, CloseOutput = closeOutput, Marker = "derived" };
                var copy = source.Copy();
                var repeated = copy.Copy();
                Require(copy.GetType() == typeof(XamlXmlWriterSettings) && repeated.GetType() == typeof(XamlXmlWriterSettings), "Copying a derived instance creates canonical XML settings without derived state.");
                Require(!ReferenceEquals(source, copy) && !ReferenceEquals(copy, repeated), "Repeated copies are independent objects.");
                Require(copy.AssumeValidInput == assumeValidInput && copy.CloseOutput == closeOutput && repeated.AssumeValidInput == assumeValidInput && repeated.CloseOutput == closeOutput, "Every flag combination survives copy and repeated copy.");
                source.AssumeValidInput = !assumeValidInput;
                source.CloseOutput = !closeOutput;
                Require(copy.AssumeValidInput == assumeValidInput && copy.CloseOutput == closeOutput, "Source mutation preserves its copy.");
                copy.AssumeValidInput = !assumeValidInput;
                copy.CloseOutput = !closeOutput;
                Require(repeated.AssumeValidInput == assumeValidInput && repeated.CloseOutput == closeOutput && source.Marker == "derived", "Copy mutation preserves repeated copies and derived source state.");
            }
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task PublicMetadata()
    {
        GuardActor(nameof(PublicMetadata));
        var type = typeof(XamlXmlWriterSettings);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(XamlWriterSettings), "Canonical public extensible class and base type.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "No additional interfaces or type annotations.");
        Require(type.GetConstructors(flags) is [{ IsPublic: true }] && type.GetConstructor(Type.EmptyTypes) is not null, "Only the parameterless constructor is declared; there is no copy constructor.");
        Require(type.GetEvents(flags).Length == 0 && !type.GetFields(flags).Any(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly), "No public or protected events or fields.");
        var properties = type.GetProperties(flags);
        Require(properties.Select(property => property.Name).Order().SequenceEqual(new[] { "AssumeValidInput", "CloseOutput" }), "Exactly the two canonical properties.");
        foreach (var property in properties)
        {
            Require(property.PropertyType == typeof(bool) && property.GetCustomAttributesData().Count == 0 && property.GetIndexParameters().Length == 0, "Ordinary unannotated boolean property.");
            Require(new NullabilityInfoContext().Create(property).ReadState == NullabilityState.NotNull, "Value type nullability is canonical.");
            foreach (var accessor in property.GetAccessors())
            {
                Require(accessor.IsPublic && !accessor.IsStatic && !accessor.IsVirtual && accessor.IsSpecialName && accessor.GetCustomAttributesData().Count == 0, "Ordinary public instance nonvirtual accessor.");
            }

            var parameter = property.SetMethod!.GetParameters().Single();
            Require(parameter.Name == "value" && !parameter.IsOptional && !parameter.HasDefaultValue && parameter.GetCustomAttributesData().Count == 0, "Canonical required setter argument.");
        }

        Require(type.GetMethods(flags).Count(method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly) == 5, "Only four property accessors and Copy are exposed.");
        var copy = type.GetMethod("Copy", Type.EmptyTypes)!;
        Require(copy.ReturnType == type && copy.IsPublic && !copy.IsStatic && !copy.IsVirtual && copy.GetCustomAttributesData().Count == 0, "Canonical nonvirtual copy method.");
        Require(new NullabilityInfoContext().Create(copy.ReturnParameter).ReadState == NullabilityState.Unknown, "The copy result has canonical oblivious nullability.");
        return Task.CompletedTask;
    }

    private static void GuardActor(string test)
    {
        var actor = typeof(XamlXmlWriterSettings).Assembly;
        var expectedPath = Environment.GetEnvironmentVariable("XAML_XML_WRITER_SETTINGS_EXPECTED_PATH");
        var expectedMvid = Environment.GetEnvironmentVariable("XAML_XML_WRITER_SETTINGS_EXPECTED_MVID");
        var receipts = Environment.GetEnvironmentVariable("XAML_XML_WRITER_SETTINGS_RUNTIME_RECEIPTS");
        Require(expectedPath is not null && expectedMvid is not null && receipts is not null, "The launch binds the frozen actor and receipt destination.");
        Require(Path.GetFullPath(actor.Location) == expectedPath && actor.ManifestModule.ModuleVersionId == Guid.Parse(expectedMvid!), "The loaded actor path and MVID match the producer.");
        File.WriteAllText(Path.Combine(receipts!, test + ".json"), JsonSerializer.Serialize(new { test, path = actor.Location, mvid = actor.ManifestModule.ModuleVersionId, expectedPath, expectedMvid }));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class DerivedSettings : XamlXmlWriterSettings
    {
        public string? Marker { get; set; }
    }
}
