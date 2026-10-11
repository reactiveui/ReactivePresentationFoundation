// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies markup compatibility MustUnderstand behavior in the XML XAML reader.</summary>
public sealed class XamlMustUnderstandTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The XML Schema instance namespace.</summary>
    private const string XmlSchemaInstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>The test fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The unknown namespace used by failure cases.</summary>
    private const string UnknownNamespace = "urn:rpf:must-understand:unknown";

    /// <summary>The physical line containing the failing compatibility attribute.</summary>
    private const int ErrorAttributeLine = 3;

    /// <summary>Known XML, XAML, compatibility, XML Schema instance, and fixture namespaces pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownPredefinedAndFixtureNamespacesAreAccepted()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                  xmlns:xsi="{XmlSchemaInstanceNamespace}"
                                  mc:MustUnderstand="xmlns xml x xsi mc t">
              <t:ProcessContentItem Name="known" />
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("known");
    }

    /// <summary>An unsupported namespace fails even when also declared ignorable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedIgnorableNamespaceStillFails()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}"
                                  mc:Ignorable="u" mc:MustUnderstand="u" />
            """;

        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>An undeclared prefix in MustUnderstand is a typed XML compatibility error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedPrefixFails()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  mc:MustUnderstand="missing" />
            """;

        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>An empty MustUnderstand prefix list is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyMustUnderstandIsAccepted()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  mc:MustUnderstand="">
              <t:ProcessContentItem Name="empty" />
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("empty");
    }

    /// <summary>A nested prefix rebind is resolved in the nested element's lexical scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedPrefixRebindToUnsupportedNamespaceFails()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{FixtureNamespace}"
                                  mc:MustUnderstand="u">
              <t:ProcessContentHost xmlns:u="{UnknownNamespace}" mc:MustUnderstand="u" />
            </t:ProcessContentHost>
            """;

        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>SkipXmlCompatibilityProcessing leaves MustUnderstand visible as a directive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipCompatibilityProcessingExposesMustUnderstandDirective()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}" mc:MustUnderstand="u" />
            """;
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        var hasDirective = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member.IsDirective && reader.Member.Name == "MustUnderstand")
            {
                hasDirective = true;
            }
        }

        await Assert.That(hasDirective).IsTrue();
    }

    /// <summary>MustUnderstand errors retain physical source coordinates without line-info settings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorReportsPhysicalAttributeLineWithoutLineInfoSetting()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  mc:MustUnderstand="missing" />
            """;

        XmlException error = ReadXmlError(markup, provideLineInfo: false);
        await Assert.That(error.LineNumber).IsEqualTo(ErrorAttributeLine);
        await Assert.That(error.LinePosition).IsGreaterThan(0);
    }

    /// <summary>MustUnderstand prefix lists split only on literal spaces, as do Ignorable lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedTabDoesNotSeparateIgnorablePrefixes()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}"
                                  mc:Ignorable="u&#x9;t" />
            """;

        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Loads a markup document through the XML reader and object writer.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The constructed host.</returns>
    private static ProcessContentHost ReadHost(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        return writer.Result as ProcessContentHost
            ?? throw new InvalidOperationException("The XAML object writer did not produce a compatibility host.");
    }

    /// <summary>Reads all nodes so deferred compatibility errors are observed.</summary>
    /// <param name="markup">The XML XAML source.</param>
    private static void DrainReader(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }
    }

    /// <summary>Returns the compatibility error for an input document.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <param name="provideLineInfo">Whether public line info is enabled.</param>
    /// <returns>The thrown XML exception.</returns>
    private static XmlException ReadXmlError(string markup, bool provideLineInfo)
    {
        try
        {
            using var reader = new XamlXmlReader(
                new StringReader(markup),
                new XamlXmlReaderSettings { ProvideLineInfo = provideLineInfo });
            while (!reader.IsEof)
            {
                _ = reader.Read();
            }
        }
        catch (XmlException error)
        {
            return error;
        }

        throw new InvalidOperationException("The reader did not reject the unsupported namespace.");
    }
}
