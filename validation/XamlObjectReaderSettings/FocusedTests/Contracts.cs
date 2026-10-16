using System.Reflection;
using System.Xaml;

namespace XamlObjectReaderSettingsTests;

public sealed class Contracts
{
    [Test]
    public Task DefaultsAndMutations()
    {
        var first = new XamlObjectReaderSettings();
        var second = new XamlObjectReaderSettings();
        Check(first, 0, null, null);
        Check(second, 0, null, null);
        first.RequireExplicitContentVisibility = true;
        Require(first.RequireExplicitContentVisibility && !second.RequireExplicitContentVisibility);
        first.RequireExplicitContentVisibility = false;
        Require(!first.RequireExplicitContentVisibility);
        var empty = new XamlReaderSettings(null);
        Require(!empty.AllowProtectedMembersOnRoot && !empty.IgnoreUidsOnPropertyElements && !empty.ProvideLineInfo && !empty.ValuesMustBeString && empty.BaseUri is null && empty.LocalAssembly is null);
        return Task.CompletedTask;
    }

    [Test]
    public Task InheritedSettingsAndBaseCopy()
    {
        foreach (var mask in Enumerable.Range(0, 32))
        foreach (var uri in new Uri?[] { null, new("relative/../path?x=1", UriKind.Relative), new("https://example.test/base?q=1#fragment"), new("", UriKind.Relative) })
        foreach (var assembly in new Assembly?[] { null, typeof(object).Assembly, typeof(XamlObjectReaderSettings).Assembly })
        {
            var source = new XamlObjectReaderSettings();
            Set(source, mask, uri, assembly);
            Check(source, mask, uri, assembly);
            var copy = new XamlReaderSettings(source);
            CheckBase(copy, mask, uri, assembly);
            Set(source, mask ^ 31, null, null);
            Check(source, mask ^ 31, null, null);
            CheckBase(copy, mask, uri, assembly);
            copy.ProvideLineInfo = !copy.ProvideLineInfo;
            Check(source, mask ^ 31, null, null);
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task DerivedShadowPropertiesAndBaseCopy()
    {
        var derived = new DerivedSettings { RequireExplicitContentVisibility = true, ProvideLineInfo = true };
        XamlObjectReaderSettings canonical = derived;
        Require(!canonical.RequireExplicitContentVisibility && !canonical.ProvideLineInfo);
        canonical.RequireExplicitContentVisibility = true;
        canonical.ProvideLineInfo = true;
        var copied = new XamlReaderSettings(derived);
        Require(copied.ProvideLineInfo);
        canonical.RequireExplicitContentVisibility = false;
        canonical.ProvideLineInfo = false;
        Require(derived.RequireExplicitContentVisibility && derived.ProvideLineInfo && copied.ProvideLineInfo);
        return Task.CompletedTask;
    }

    [Test]
    public Task ExactPublicSurface()
    {
        var type = typeof(XamlObjectReaderSettings);
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(XamlReaderSettings));
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0);
        Require(type.GetConstructors(flags).Length == 1 && type.GetConstructor(Type.EmptyTypes) is not null);
        Require(type.GetConstructor([type]) is null && type.GetConstructor([typeof(XamlReaderSettings)]) is null);
        Require(type.GetMethods(flags).Count(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) == 2);
        var properties = type.GetProperties(flags);
        Require(properties.Length == 1);
        var property = properties.Single();
        Require(property.Name == "RequireExplicitContentVisibility" && property.PropertyType == typeof(bool));
        Require(property.Attributes == PropertyAttributes.None && property.GetIndexParameters().Length == 0 && property.GetCustomAttributesData().Count == 0);
        foreach (var accessor in property.GetAccessors())
        {
            Require(accessor.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName));
            Require(accessor.GetCustomAttributesData().Count == 0 && accessor.ReturnParameter.GetCustomAttributesData().Count == 0);
        }

        Require(property.SetMethod!.GetParameters() is [{ Name: "value", Attributes: ParameterAttributes.None }]);
        return Task.CompletedTask;
    }

    private static void Set(XamlObjectReaderSettings settings, int mask, Uri? uri, Assembly? assembly)
    {
        settings.AllowProtectedMembersOnRoot = (mask & 1) != 0;
        settings.IgnoreUidsOnPropertyElements = (mask & 2) != 0;
        settings.ProvideLineInfo = (mask & 4) != 0;
        settings.ValuesMustBeString = (mask & 8) != 0;
        settings.RequireExplicitContentVisibility = (mask & 16) != 0;
        settings.BaseUri = uri;
        settings.LocalAssembly = assembly;
    }

    private static void Check(XamlObjectReaderSettings settings, int mask, Uri? uri, Assembly? assembly)
    {
        CheckBase(settings, mask, uri, assembly);
        Require(settings.RequireExplicitContentVisibility == ((mask & 16) != 0));
    }

    private static void CheckBase(XamlReaderSettings settings, int mask, Uri? uri, Assembly? assembly)
    {
        Require(settings.AllowProtectedMembersOnRoot == ((mask & 1) != 0));
        Require(settings.IgnoreUidsOnPropertyElements == ((mask & 2) != 0));
        Require(settings.ProvideLineInfo == ((mask & 4) != 0));
        Require(settings.ValuesMustBeString == ((mask & 8) != 0));
        Require(ReferenceEquals(settings.BaseUri, uri) && ReferenceEquals(settings.LocalAssembly, assembly));
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Observed settings contract mismatch.");
        }
    }

    private sealed class DerivedSettings : XamlObjectReaderSettings
    {
        public new bool RequireExplicitContentVisibility { get; set; }

        public new bool ProvideLineInfo { get; set; }
    }
}
