// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Generators.Tests;

/// <summary>Checks the module initializer that registers the XAML namespaces an assembly maps.</summary>
public sealed class XamlNamespaceRegistrationTests
{
    /// <summary>The attribute contracts and the registry that accepts namespace registrations.</summary>
    private const string Contracts = """
        namespace System.Windows.Markup
        {
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace) : System.Attribute
            {
                public string XmlNamespace { get; } = xmlNamespace;
                public string ClrNamespace { get; } = clrNamespace;
                public string AssemblyName { get; set; } = string.Empty;
            }
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class XmlnsPrefixAttribute(string xmlNamespace, string prefix) : System.Attribute
            {
                public string XmlNamespace { get; } = xmlNamespace;
                public string Prefix { get; } = prefix;
            }
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class XmlnsCompatibleWithAttribute(string oldNamespace, string newNamespace) : System.Attribute
            {
                public string OldNamespace { get; } = oldNamespace;
                public string NewNamespace { get; } = newNamespace;
            }
        }
        namespace RPF
        {
            public static class XamlSchemaTypeRegistry
            {
                public static void RegisterXmlnsAttributes(System.Reflection.Assembly assembly, params System.Attribute[] attributes) { }
                public static void RegisterNamespace(System.Reflection.Assembly assembly, string clrNamespace, System.Func<System.Type[]> types) { }
            }
        }
        """;

    /// <summary>The contracts of a registry that predates namespace registration.</summary>
    private const string LegacyContracts = """
        namespace System.Windows.Markup
        {
            [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = true)]
            public sealed class XmlnsDefinitionAttribute(string xmlNamespace, string clrNamespace) : System.Attribute
            {
                public string XmlNamespace { get; } = xmlNamespace;
                public string ClrNamespace { get; } = clrNamespace;
            }
        }
        namespace RPF
        {
            public static class XamlSchemaTypeRegistry
            {
                public static void RegisterNamespace(System.Reflection.Assembly assembly, string clrNamespace, params System.Type[] types) { }
            }
        }
        """;

    /// <summary>An assembly that maps two CLR namespaces to one XML namespace, with a prefix and a compatibility declaration.</summary>
    private const string MappedSource = """
        using System.Windows.Markup;
        [assembly: XmlnsDefinition("urn:sample", "Sample.Controls")]
        [assembly: XmlnsDefinition("urn:sample", "Sample.Models")]
        [assembly: XmlnsPrefix("urn:sample", "sm")]
        [assembly: XmlnsCompatibleWith("urn:sample:old", "urn:sample")]
        namespace Sample.Controls
        {
            public class Button { }
            internal class Hidden { }
            public class Box<T> { }
            public class Outer
            {
                public class Inner { }
                private class Secret { }
            }
            [System.Obsolete("Gone", true)]
            public class Gone { }
        }
        namespace Sample.Models
        {
            public enum Mode { First }
        }
        namespace Sample.Other
        {
            public class Unmapped { }
        }
        """;

    /// <summary>An assembly that maps one CLR namespace.</summary>
    private const string LegacySource = """
        using System.Windows.Markup;
        [assembly: XmlnsDefinition("urn:sample", "Sample.Controls")]
        namespace Sample.Controls
        {
            public class Button { }
        }
        """;

    /// <summary>An assembly that declares no XML namespace mapping.</summary>
    private const string UnmappedSource = """
        namespace Sample.Plain
        {
            public class Item { }
        }
        """;

    /// <summary>The generated call that registers the first mapping.</summary>
    private const string DefinitionCall = "new global::System.Windows.Markup.XmlnsDefinitionAttribute(\"urn:sample\", \"Sample.Controls\")";

    /// <summary>The registry call that every generated registration makes.</summary>
    private const string RegisterCall = "RegisterXmlnsAttributes";

    /// <summary>An assembly with mappings gets one module initializer that registers the declarations and one manifest per mapped namespace.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MappedAssemblyRegistersDeclarationsAndManifests()
    {
        var result = GeneratorRun.Generate(MappedSource, Contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("[global::System.Runtime.CompilerServices.ModuleInitializer]", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains(DefinitionCall, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XmlnsDefinitionAttribute(\"urn:sample\", \"Sample.Models\")", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XmlnsPrefixAttribute(\"urn:sample\", \"sm\")", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XmlnsCompatibleWithAttribute(\"urn:sample:old\", \"urn:sample\")", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterNamespace(", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The manifest lists every type a generated class can name, unbound for generics, and leaves the rest out.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManifestListsNameableTypesOfMappedNamespacesOnly()
    {
        var result = GeneratorRun.Generate(MappedSource, Contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("typeof(global::Sample.Controls.Button)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Sample.Controls.Hidden)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Sample.Controls.Box<>)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Sample.Controls.Outer.Inner)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("typeof(global::Sample.Models.Mode)", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("Secret", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("Gone", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("Unmapped", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>An assembly without namespace mappings gets no registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmappedAssemblyGetsNoRegistration()
    {
        var result = GeneratorRun.Generate(UnmappedSource, Contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains(RegisterCall, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A registry that predates namespace registration receives no generated call.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyRegistryGetsNoRegistration()
    {
        var result = GeneratorRun.Generate(LegacySource, LegacyContracts);

        await Assert.That(result.Source.Contains(RegisterCall, StringComparison.Ordinal)).IsFalse();
    }
}
