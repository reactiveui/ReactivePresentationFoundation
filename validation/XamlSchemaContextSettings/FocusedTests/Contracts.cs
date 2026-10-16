using System.Reflection;
using System.Xaml;

namespace SchemaSettingsFocused;

public sealed class Contracts
{
    [Test]
    public Task DefaultsAndNullCopy()
    {
        var first = new XamlSchemaContextSettings();
        var second = new XamlSchemaContextSettings(null);
        Check(first, 0);
        Check(second, 0);
        Set(first, 3);
        Check(second, 0);
        return Task.CompletedTask;
    }

    [Test]
    public Task AllStatesCopyAndMutate()
    {
        foreach (var mask in Enumerable.Range(0, 4))
        foreach (var derived in new[] { false, true })
        {
            XamlSchemaContextSettings source = derived ? new HiddenSettings() : new XamlSchemaContextSettings();
            Set(source, mask);
            var copy = new XamlSchemaContextSettings(source);
            Check(copy, mask);
            Require(!ReferenceEquals(copy, source) && copy.GetType() == typeof(XamlSchemaContextSettings));
            Set(source, mask ^ 3);
            Check(copy, mask);
            Set(copy, 0);
            Check(source, mask ^ 3);
            var child = new InheritedSettings(source);
            Check(child, mask ^ 3);
        }
        Check(new InheritedSettings(null), 0);
        return Task.CompletedTask;
    }

    [Test]
    public Task Metadata()
    {
        var type = typeof(XamlSchemaContextSettings);
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed && type.BaseType == typeof(object));
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0);
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var constructors = type.GetConstructors(flags).Where(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly).ToArray();
        Require(constructors.Length == 2 && type.GetConstructor(Type.EmptyTypes) is not null);
        var copy = type.GetConstructor([type])!;
        Require(copy.IsPublic && copy.GetParameters() is [{ Name: "settings", Attributes: ParameterAttributes.None }]);
        Require(new NullabilityInfoContext().Create(copy.GetParameters()[0]).ReadState == NullabilityState.Unknown);
        var properties = type.GetProperties(flags);
        Require(properties.Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(new[] { "FullyQualifyAssemblyNamesInClrNamespaces", "SupportMarkupExtensionsWithDuplicateArity" }));
        Require(type.GetMethods(flags).Count(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) == 4);
        foreach (var property in properties)
        {
            Require(property.PropertyType == typeof(bool) && property.GetIndexParameters().Length == 0 && property.GetCustomAttributesData().Count == 0);
            foreach (var accessor in property.GetAccessors(true))
            {
                Require(accessor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName));
                Require(accessor.GetCustomAttributesData().Count == 0 && accessor.ReturnParameter.GetCustomAttributesData().Count == 0);
            }
            Require(property.SetMethod!.GetParameters() is [{ Name: "value", Attributes: ParameterAttributes.None }]);
        }
        return Task.CompletedTask;
    }

    private static void Check(XamlSchemaContextSettings settings, int mask)
    {
        Require(settings.FullyQualifyAssemblyNamesInClrNamespaces == ((mask & 1) != 0));
        Require(settings.SupportMarkupExtensionsWithDuplicateArity == ((mask & 2) != 0));
    }

    private static void Set(XamlSchemaContextSettings settings, int mask)
    {
        settings.FullyQualifyAssemblyNamesInClrNamespaces = (mask & 1) != 0;
        settings.SupportMarkupExtensionsWithDuplicateArity = (mask & 2) != 0;
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Schema settings contract failed.");
    }

    private sealed class HiddenSettings : XamlSchemaContextSettings
    {
        public new bool FullyQualifyAssemblyNamesInClrNamespaces => true;
        public new bool SupportMarkupExtensionsWithDuplicateArity => true;
    }

    private sealed class InheritedSettings(XamlSchemaContextSettings? settings) : XamlSchemaContextSettings(settings);
}
