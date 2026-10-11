// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies compatible XML namespace mappings exposed by the XAML reader.</summary>
public sealed class XamlNamespaceMappingTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The XAML language namespace.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The old XML namespace used for compatible mapping.</summary>
    private const string OldNamespace = "urn:rpf:xaml-namespace:old";

    /// <summary>An intermediate XML namespace in a compatibility chain.</summary>
    private const string IntermediateNamespace = "urn:rpf:xaml-namespace:intermediate";

    /// <summary>An unsupported XML namespace.</summary>
    private const string UnsupportedNamespace = "urn:rpf:xaml-namespace:unsupported";

    /// <summary>An alternate XML namespace compatible with the markup compatibility namespace.</summary>
    private const string CompatibilityAliasNamespace = "urn:rpf:xaml-namespace:mc-alias";

    /// <summary>The replacement namespace URI emitted for the old namespace.</summary>
    private const string ReplacementNamespace = FixtureNamespace;

    /// <summary>The number of times a namespace callback should be consulted after it is cached.</summary>
    private const int SingleCallbackCount = 1;

    /// <summary>The prefix bound to the mapped element namespace.</summary>
    private const string RootPrefix = "t";

    /// <summary>The prefix bound to the XAML language namespace.</summary>
    private const string TypePrefix = "x";

    /// <summary>The prefix bound to the attached member namespace.</summary>
    private const string AttachedPrefix = "p";

    /// <summary>The prefix bound to the compatibility namespace.</summary>
    private const string CompatibilityPrefix = "mc";

    /// <summary>A prefix bound to an alias namespace compatible with the compatibility namespace.</summary>
    private const string CompatibilityAliasPrefix = "c";

    /// <summary>The prefix bound to an optional namespace.</summary>
    private const string UnknownPrefix = "u";

    /// <summary>The unrecognized attribute name used by compatibility tests.</summary>
    private const string UnknownAttributeName = "Flag";

    /// <summary>Maps element, ordinary attribute, attached member, namespace declarations, and type arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibleNamespaceFlowsThroughXamlNamesAndBindings()
    {
        const string typeExtension = $"{{{TypePrefix}:Type {RootPrefix}:{nameof(ProcessContentItem)}}}";
        const string markup = $"""
            <{RootPrefix}:{nameof(MemberTarget)} xmlns:{RootPrefix}="{OldNamespace}" xmlns:{TypePrefix}="{XamlNamespace}"
                            xmlns:{AttachedPrefix}="{OldNamespace}"
                            {AttachedPrefix}:AttachedOwner.AttachedValue="{typeExtension}" />
            """;
        using var reader = new XamlXmlReader(new StringReader(markup), new MappingSchemaContext(
            new Dictionary<string, string> { [OldNamespace] = ReplacementNamespace }));
        var declarations = new List<NamespaceDeclaration>();
        XamlType? rootType = null;
        bool foundAttachableMember = false;
        bool foundTypeExtension = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.NamespaceDeclaration)
            {
                declarations.Add(reader.Namespace);
            }
            else if (reader.NodeType == XamlNodeType.StartObject)
            {
                rootType ??= reader.Type;
                foundTypeExtension |= reader.Type.UnderlyingType == typeof(System.Windows.Markup.TypeExtension);
            }
            else if (reader.NodeType == XamlNodeType.StartMember)
            {
                foundAttachableMember |= reader.Member.Name == AttachedOwner.AttachedValueName && reader.Member.IsAttachable;
            }
        }

        await Assert.That(rootType!.UnderlyingType).IsEqualTo(typeof(MemberTarget));
        await Assert.That(foundAttachableMember).IsTrue();
        await Assert.That(foundTypeExtension).IsTrue();
        bool foundRootBinding = false;
        bool foundAttachedBinding = false;
        foreach (NamespaceDeclaration declaration in declarations)
        {
            foundRootBinding |= declaration.Prefix == RootPrefix && declaration.Namespace == ReplacementNamespace;
            foundAttachedBinding |= declaration.Prefix == AttachedPrefix && declaration.Namespace == ReplacementNamespace;
        }

        await Assert.That(foundRootBinding).IsTrue();
        await Assert.That(foundAttachedBinding).IsTrue();
    }

    /// <summary>Resolves chains to the final namespace when a compatible namespace is itself mapped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibleNamespaceChainUsesFinalNamespace()
    {
        const string markup = $"<{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}=\"{OldNamespace}\" />";
        using var reader = new XamlXmlReader(new StringReader(markup), new MappingSchemaContext(
            new Dictionary<string, string>
            {
                [OldNamespace] = IntermediateNamespace,
                [IntermediateNamespace] = ReplacementNamespace,
            }));
        XamlType? rootType = null;
        string? rootBinding = null;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.NamespaceDeclaration && reader.Namespace.Prefix == RootPrefix)
            {
                rootBinding = reader.Namespace.Namespace;
            }
            else if (reader.NodeType == XamlNodeType.StartObject)
            {
                rootType = reader.Type;
            }
        }

        await Assert.That(rootType!.UnderlyingType).IsEqualTo(typeof(ProcessContentHost));
        await Assert.That(rootBinding).IsEqualTo(ReplacementNamespace);
    }

    /// <summary>Maps the default namespace for both emitted bindings and element resolution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultNamespaceUsesCompatibleBinding()
    {
        const string markup = $"<{nameof(ProcessContentHost)} xmlns=\"{OldNamespace}\" />";
        using var reader = new XamlXmlReader(new StringReader(markup), new MappingSchemaContext(
            new Dictionary<string, string> { [OldNamespace] = ReplacementNamespace }));
        bool foundDefaultBinding = false;
        bool foundHost = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.NamespaceDeclaration)
            {
                foundDefaultBinding |= reader.Namespace.Prefix.Length == 0 && reader.Namespace.Namespace == ReplacementNamespace;
            }
            else if (reader.NodeType == XamlNodeType.StartObject)
            {
                foundHost |= reader.Type.UnderlyingType == typeof(ProcessContentHost);
            }
        }

        await Assert.That(foundDefaultBinding).IsTrue();
        await Assert.That(foundHost).IsTrue();
    }

    /// <summary>Resolves a generic type argument through a compatible prefix binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericArgumentUsesCompatiblePrefixBinding()
    {
        const string collectionNamespace = "clr-namespace:System.Collections.Generic;assembly=System.Private.CoreLib";
        const string markup = $"""
            <g:List xmlns:g="{collectionNamespace}" xmlns:x="{XamlNamespace}" xmlns:t="{OldNamespace}"
                    x:TypeArguments="t:ProcessContentItem" />
            """;
        using var reader = new XamlXmlReader(new StringReader(markup), new MappingSchemaContext(
            new Dictionary<string, string> { [OldNamespace] = ReplacementNamespace }));
        Type? rootType = null;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                rootType ??= reader.Type.UnderlyingType;
            }
        }

        await Assert.That(rootType).IsEqualTo(typeof(List<ProcessContentItem>));
    }

    /// <summary>Rejects a cyclic compatible namespace chain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibleNamespaceCycleIsRejected()
    {
        const string markup = $"<{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}=\"{OldNamespace}\" />";
        var schema = new MappingSchemaContext(new Dictionary<string, string>
        {
            [OldNamespace] = IntermediateNamespace,
            [IntermediateNamespace] = OldNamespace,
        });

        await Assert.That(() => Drain(markup, schema)).Throws<XmlException>();
    }

    /// <summary>Caches an unsupported namespace result while ignoring its qualified attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedNamespaceCallbackIsCached()
    {
        const string markup = $"""
            <{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}="{FixtureNamespace}" xmlns:{CompatibilityPrefix}="{CompatibilityNamespace}"
                                  xmlns:{UnknownPrefix}="{UnsupportedNamespace}" {UnknownPrefix}:{UnknownAttributeName}="one" {CompatibilityPrefix}:Ignorable="{UnknownPrefix}">
              <{UnknownPrefix}:Unknown {UnknownPrefix}:{UnknownAttributeName}="two" />
            </{RootPrefix}:{nameof(ProcessContentHost)}>
            """;
        var schema = new CountingSchemaContext(UnsupportedNamespace, isSupported: false, mappedNamespace: null);
        Drain(markup, schema);
        await Assert.That(schema.CountFor(UnsupportedNamespace)).IsEqualTo(SingleCallbackCount);
    }

    /// <summary>Caches supported callbacks whose mapped namespace is null or empty as identity mappings.</summary>
    /// <param name="mappedNamespace">The callback output URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task EmptyCompatibleNamespaceCallbackIsCached(string? mappedNamespace)
    {
        const string markup = $"""
            <{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}="{FixtureNamespace}" xmlns:{CompatibilityPrefix}="{CompatibilityNamespace}"
                                  xmlns:{UnknownPrefix}="{UnsupportedNamespace}" {CompatibilityPrefix}:MustUnderstand="{UnknownPrefix}" />
            """;
        var schema = new CountingSchemaContext(UnsupportedNamespace, isSupported: true, mappedNamespace);
        Drain(markup, schema);
        await Assert.That(schema.CountFor(UnsupportedNamespace)).IsEqualTo(SingleCallbackCount);
    }

    /// <summary>Skips namespace compatibility processing when the reader setting requests it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipSettingPreservesSourceNamespaceBinding()
    {
        const string markup = $"<{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}=\"{OldNamespace}\" />";
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new MappingSchemaContext(new Dictionary<string, string> { [OldNamespace] = ReplacementNamespace }),
            new() { SkipXmlCompatibilityProcessing = true });
        string? rootBinding = null;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.NamespaceDeclaration && reader.Namespace.Prefix == RootPrefix)
            {
                rootBinding = reader.Namespace.Namespace;
            }
        }

        await Assert.That(rootBinding).IsEqualTo(OldNamespace);
    }

    /// <summary>Expands omitted assembly names using the local assembly's full identity.</summary>
    /// <param name="localNamespace">The CLR namespace with an omitted or empty assembly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("clr-namespace:RPF.Presentation.Tests")]
    [Arguments("clr-namespace:RPF.Presentation.Tests;assembly=")]
    public async Task LocalAssemblyNamespaceUsesFullAssemblyIdentity(string localNamespace)
    {
        string markup = $"<{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}=\"{localNamespace}\" />";
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new XamlSchemaContext(),
            new() { LocalAssembly = typeof(ProcessContentHost).Assembly });
        string? rootBinding = null;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.NamespaceDeclaration && reader.Namespace.Prefix == RootPrefix)
            {
                rootBinding = reader.Namespace.Namespace;
            }
        }

        string expectedNamespace = $"clr-namespace:RPF.Presentation.Tests;assembly={typeof(ProcessContentHost).Assembly.FullName}";
        await Assert.That(rootBinding).IsEqualTo(expectedNamespace);
    }

    /// <summary>Rechecks an earlier unknown qualified attribute after a later Ignorable declaration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IgnorableDeclarationRechecksEarlierUnknownAttribute()
    {
        const string markup = $"""
            <{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}="{FixtureNamespace}" xmlns:{CompatibilityPrefix}="{CompatibilityNamespace}"
                                  xmlns:{UnknownPrefix}="{UnsupportedNamespace}">
              <{CompatibilityPrefix}:AlternateContent>
                <{CompatibilityPrefix}:Choice Requires="{RootPrefix}" {UnknownPrefix}:{UnknownAttributeName}="value" {CompatibilityPrefix}:Ignorable="{UnknownPrefix}">
                  <{RootPrefix}:{nameof(ProcessContentItem)} Name="selected" />
                </{CompatibilityPrefix}:Choice>
                <{CompatibilityPrefix}:Fallback><{RootPrefix}:{nameof(ProcessContentItem)} Name="fallback" /></{CompatibilityPrefix}:Fallback>
              </{CompatibilityPrefix}:AlternateContent>
            </{RootPrefix}:{nameof(ProcessContentHost)}>
            """;
        ProcessContentHost host = ReadHost(markup, new CountingSchemaContext(UnsupportedNamespace, isSupported: false, mappedNamespace: null));
        await Assert.That(host.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)host.Children[0]).Name).IsEqualTo("selected");
    }

    /// <summary>Accepts a compatible alias namespace on markup compatibility elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibleAliasNamespaceIsAcceptedForCompatibilityElements()
    {
        const string markup = $"""
            <{RootPrefix}:{nameof(ProcessContentHost)} xmlns:{RootPrefix}="{FixtureNamespace}"
                xmlns:{CompatibilityAliasPrefix}="{CompatibilityAliasNamespace}">
              <{CompatibilityAliasPrefix}:AlternateContent>
                <{CompatibilityAliasPrefix}:Choice Requires="{RootPrefix}">
                  <{RootPrefix}:{nameof(ProcessContentItem)} Name="selected" />
                </{CompatibilityAliasPrefix}:Choice>
                <{CompatibilityAliasPrefix}:Fallback><{RootPrefix}:{nameof(ProcessContentItem)} Name="fallback" /></{CompatibilityAliasPrefix}:Fallback>
              </{CompatibilityAliasPrefix}:AlternateContent>
            </{RootPrefix}:{nameof(ProcessContentHost)}>
            """;
        ProcessContentHost host = ReadHost(markup, new MappingSchemaContext(
            new Dictionary<string, string> { [CompatibilityAliasNamespace] = CompatibilityNamespace }));
        await Assert.That(host.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)host.Children[0]).Name).IsEqualTo("selected");
    }

    /// <summary>Reads and drains a XAML document so deferred compatibility errors surface.</summary>
    /// <param name="markup">The XML XAML document.</param>
    /// <param name="schema">The schema context used to resolve namespace compatibility.</param>
    private static void Drain(string markup, XamlSchemaContext schema)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), schema);
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }
    }

    /// <summary>Reads a XAML document into its fixture host.</summary>
    /// <param name="markup">The XML XAML document.</param>
    /// <param name="schema">The schema context used to resolve namespace compatibility.</param>
    /// <returns>The populated content host.</returns>
    private static ProcessContentHost ReadHost(string markup, XamlSchemaContext schema)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), schema);
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        return writer.Result as ProcessContentHost
            ?? throw new InvalidOperationException("The XAML object writer did not produce a process-content host.");
    }

    /// <summary>Provides explicit compatible namespace mappings for a test reader.</summary>
    /// <param name="mappings">The source and compatible namespace pairs.</param>
    private sealed class MappingSchemaContext(IReadOnlyDictionary<string, string> mappings) : XamlSchemaContext
    {
        /// <inheritdoc/>
        public override bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
        {
            if (mappings.TryGetValue(xamlNamespace, out var mapped))
            {
                compatibleNamespace = mapped;
                return true;
            }

            return base.TryGetCompatibleXamlNamespace(xamlNamespace, out compatibleNamespace);
        }
    }

    /// <summary>Counts compatibility lookups for one namespace and returns a configured callback result.</summary>
    /// <param name="targetNamespace">The namespace whose callback result is configured.</param>
    /// <param name="isSupported">Whether the configured namespace is supported.</param>
    /// <param name="mappedNamespace">The compatible namespace returned by the callback.</param>
    private sealed class CountingSchemaContext(string targetNamespace, bool isSupported, string? mappedNamespace) : XamlSchemaContext
    {
        /// <summary>The number of compatibility lookups for the target URI.</summary>
        private int _targetCalls;

        /// <inheritdoc/>
        public override bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
        {
            if (xamlNamespace == targetNamespace)
            {
                _targetCalls++;
                compatibleNamespace = mappedNamespace!;
                return isSupported;
            }

            return base.TryGetCompatibleXamlNamespace(xamlNamespace, out compatibleNamespace);
        }

        /// <summary>Gets the number of calls made for the configured namespace.</summary>
        /// <param name="xamlNamespace">The XML namespace URI.</param>
        /// <returns>The number of matching callback calls.</returns>
        internal int CountFor(string xamlNamespace) => xamlNamespace == targetNamespace ? _targetCalls : 0;
    }
}
