using System.Reflection;
using System.Xaml;

namespace RPF.System.Xaml.FocusedTests;

public sealed class Contracts
{
    [Test]
    public Task DefaultsAndNullCopy()
    {
        var first = new XamlXmlReaderSettings();
        var second = new XamlXmlReaderSettings(null);
        Check(first, 0, null, null, null);
        Check(second, 0, null, null, null);
        first.XmlLang = "changed";
        first.CloseInput = true;
        Require(second.XmlLang is null && !second.CloseInput, "Instances are independent.");
        return Task.CompletedTask;
    }

    [Test]
    public Task AllSettingsCopyIndependently()
    {
        foreach (var mask in Enumerable.Range(0, 128))
        foreach (var uri in new Uri?[] { null, new("relative/../path?x=1", UriKind.Relative), new("https://example.test/base?q=1#fragment"), new("", UriKind.Relative) })
        foreach (var assembly in new Assembly?[] { null, typeof(object).Assembly, typeof(XamlXmlReaderSettings).Assembly })
        foreach (var language in new string?[] { null, "", "en-US", "fr", "invalid language !", "  ", "zh-Hant-TW" })
        {
            var source = new DerivedSettings();
            Set(source, mask, uri, assembly, language);
            Check(source, mask, uri, assembly, language);
            var copy = new XamlXmlReaderSettings(source);
            Check(copy, mask, uri, assembly, language);
            var baseCopy = new XamlReaderSettings(source);
            Require(baseCopy.AllowProtectedMembersOnRoot == source.AllowProtectedMembersOnRoot && baseCopy.IgnoreUidsOnPropertyElements == source.IgnoreUidsOnPropertyElements && baseCopy.ProvideLineInfo == source.ProvideLineInfo && baseCopy.ValuesMustBeString == source.ValuesMustBeString && ReferenceEquals(baseCopy.BaseUri, uri) && ReferenceEquals(baseCopy.LocalAssembly, assembly), "Base construction accepts derived settings.");
            Set(source, mask ^ 127, null, null, "changed");
            Check(copy, mask, uri, assembly, language);
            Set(copy, mask ^ 127, uri, assembly, language);
            Check(source, mask ^ 127, null, null, "changed");
            Set(copy, mask, null, null, null);
            Check(copy, mask, null, null, null);
        }

        return Task.CompletedTask;
    }

    [Test]
    public Task PublicMetadata()
    {
        var type = typeof(XamlXmlReaderSettings);
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed && type.BaseType == typeof(XamlReaderSettings), "Canonical type flags and inheritance.");
        Require(type.GetInterfaces().Length == 0 && type.GetCustomAttributesData().Count == 0, "No extra interfaces or attributes.");
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.GetConstructors(flags).Length == 2 && type.GetConstructor(Type.EmptyTypes) is not null, "Two constructors.");
        var parameter = type.GetConstructor([type])!.GetParameters().Single();
        Require(parameter.Name == "settings" && parameter.Attributes == ParameterAttributes.None && new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, "Oblivious copy parameter.");
        var properties = type.GetProperties(flags);
        Require(properties.Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(new[] { "CloseInput", "SkipXmlCompatibilityProcessing", "XmlLang", "XmlSpacePreserve" }), "Canonical properties.");
        Require(type.GetMethods(flags).Count(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) == 8, "Eight public accessors.");
        foreach (var property in properties)
        {
            Require(property.PropertyType == (property.Name == "XmlLang" ? typeof(string) : typeof(bool)) && property.Attributes == PropertyAttributes.None && property.GetCustomAttributesData().Count == 0, "Property signature.");
            foreach (var method in property.GetAccessors(true))
            {
                Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName) && method.GetCustomAttributesData().Count == 0, "Accessor flags and attributes.");
            }

            Require(property.SetMethod!.GetParameters() is [{ Name: "value", Attributes: ParameterAttributes.None }], "Setter signature.");
        }

        var nullable = new NullabilityInfoContext().Create(type.GetProperty("XmlLang")!);
        Require(nullable.ReadState == NullabilityState.Unknown && nullable.WriteState == NullabilityState.Unknown, "Oblivious language property.");
        return Task.CompletedTask;
    }

    private static void Set(XamlXmlReaderSettings value, int mask, Uri? uri, Assembly? assembly, string? language)
    {
        value.AllowProtectedMembersOnRoot = (mask & 1) != 0;
        value.IgnoreUidsOnPropertyElements = (mask & 2) != 0;
        value.ProvideLineInfo = (mask & 4) != 0;
        value.ValuesMustBeString = (mask & 8) != 0;
        value.CloseInput = (mask & 16) != 0;
        value.SkipXmlCompatibilityProcessing = (mask & 32) != 0;
        value.XmlSpacePreserve = (mask & 64) != 0;
        value.BaseUri = uri;
        value.LocalAssembly = assembly;
        value.XmlLang = language;
    }

    private static void Check(XamlXmlReaderSettings value, int mask, Uri? uri, Assembly? assembly, string? language)
    {
        Require(value.AllowProtectedMembersOnRoot == ((mask & 1) != 0), "Protected members retained.");
        Require(value.IgnoreUidsOnPropertyElements == ((mask & 2) != 0), "UID setting retained.");
        Require(value.ProvideLineInfo == ((mask & 4) != 0), "Line info retained.");
        Require(value.ValuesMustBeString == ((mask & 8) != 0), "String values retained.");
        Require(value.CloseInput == ((mask & 16) != 0), "Input setting retained.");
        Require(value.SkipXmlCompatibilityProcessing == ((mask & 32) != 0), "Compatibility setting retained.");
        Require(value.XmlSpacePreserve == ((mask & 64) != 0), "Whitespace setting retained.");
        Require(ReferenceEquals(value.BaseUri, uri) && ReferenceEquals(value.LocalAssembly, assembly) && ReferenceEquals(value.XmlLang, language), "Reference identity retained.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class DerivedSettings : XamlXmlReaderSettings;
}
