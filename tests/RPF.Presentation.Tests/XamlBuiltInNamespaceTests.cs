// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies schema-scoped bindings for the XAML language namespace.</summary>
public sealed class XamlBuiltInNamespaceTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The test fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The built-in XAML language namespace is recognized by the default schema context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultContextResolvesBuiltInLanguageNamespace()
    {
        var schema = new XamlSchemaContext();

        bool resolved = schema.TryGetCompatibleXamlNamespace(XamlLanguage.Xaml2006Namespace, out string compatibleNamespace);

        await Assert.That(resolved).IsTrue();
        await Assert.That(compatibleNamespace).IsEqualTo(XamlLanguage.Xaml2006Namespace);
    }

    /// <summary>The language namespace is unresolved when its declaring assembly is outside the reference scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyReferenceScopeDoesNotResolveLanguageNamespace()
    {
        var schema = new XamlSchemaContext([]);

        bool resolved = schema.TryGetCompatibleXamlNamespace(XamlLanguage.Xaml2006Namespace, out string compatibleNamespace);

        await Assert.That(resolved).IsFalse();
        await Assert.That(compatibleNamespace).IsNull();
    }

    /// <summary>A schema override rejecting the language namespace is honored by MustUnderstand.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MustUnderstandUsesSchemaOverrideForBuiltInNamespace()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:x="{XamlLanguage.Xaml2006Namespace}"
                                  mc:MustUnderstand="x" />
            """;

        await Assert.That(static () => DrainReader(markup, new RejectingXamlNamespaceSchemaContext())).Throws<XmlException>();
    }

    /// <summary>A local CLR namespace is supported independently of the schema compatibility override.</summary>
    /// <param name="localNamespace">The CLR namespace URI without a named assembly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("clr-namespace:Missing")]
    [Arguments("clr-namespace:Missing;assembly=")]
    public async Task LocalAssemblyResolvesAssemblyOmissions(string localNamespace)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:local="{localNamespace}" mc:MustUnderstand="local" />
            """;
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new RejectingXamlNamespaceSchemaContext(),
            new() { LocalAssembly = typeof(ProcessContentHost).Assembly });
        bool sawRoot = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject && reader.Type.UnderlyingType == typeof(ProcessContentHost))
            {
                sawRoot = true;
            }
        }

        await Assert.That(sawRoot).IsTrue();
    }

    /// <summary>Reads all nodes so deferred compatibility errors are observed.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <param name="schema">The schema context used to resolve namespaces.</param>
    private static void DrainReader(string markup, XamlSchemaContext schema)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), schema);
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }
    }

    /// <summary>A schema context that deliberately rejects the built-in XAML language namespace.</summary>
    private sealed class RejectingXamlNamespaceSchemaContext : XamlSchemaContext
    {
        /// <inheritdoc/>
        /// <param name="xamlNamespace">The requested namespace.</param>
        /// <param name="compatibleNamespace">The compatible namespace, or null.</param>
        /// <returns>Whether the resulting namespace exists.</returns>
        public override bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
        {
            compatibleNamespace = null!;
            return false;
        }
    }
}
