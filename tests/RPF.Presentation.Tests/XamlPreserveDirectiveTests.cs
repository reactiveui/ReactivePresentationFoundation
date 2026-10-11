// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies markup compatibility preserve directive validation in the XML XAML reader.</summary>
public sealed class XamlPreserveDirectiveTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The test fixture CLR namespace URI.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>An unsupported namespace used for preserve declaration validation.</summary>
    private const string UnknownNamespace = "urn:rpf:preserve:unknown";

    /// <summary>A second prefix alias for the unknown namespace.</summary>
    private const string AliasNamespacePrefix = "alias";

    /// <summary>The first known fixture item name.</summary>
    private const string KeptName = "kept";

    /// <summary>The expected attribute line in malformed declaration documents.</summary>
    private const int ErrorAttributeLine = 3;

    /// <summary>The expected final attribute line in same-scope validation documents.</summary>
    private const int LastAttributeLine = 4;

    /// <summary>Named and wildcard preserve entries are accepted by both directives.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <param name="entry">The namespace-qualified preserve entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", "u:Wrap")]
    [Arguments("PreserveElements", "u:*")]
    [Arguments("PreserveAttributes", "u:Flag")]
    [Arguments("PreserveAttributes", "u:*")]
    public async Task NamedAndWildcardEntriesAreAccepted(string directive, string entry)
    {
        string markup = CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"{entry}\"");

        await Assert.That(DrainReader(markup)).IsGreaterThan(0);
    }

    /// <summary>Valid preserve declarations do not preserve ignored wrappers or attributes.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task ValidDeclarationsLeaveIgnorableContentIgnored(string directive)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}"
                                  mc:Ignorable="u" mc:{directive}="u:*">
              <u:Wrap><t:ProcessContentItem Name="dropped" /></u:Wrap>
              <t:ProcessContentItem u:Flag="ignored" Name="{KeptName}" />
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(KeptName);

        using var reader = new XamlXmlReader(new StringReader(markup));
        var hasUnknownAttributeNode = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member.Name == "Flag")
            {
                hasUnknownAttributeNode = true;
            }
        }

        await Assert.That(hasUnknownAttributeNode).IsFalse();
    }

    /// <summary>An empty preserve declaration is accepted.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task EmptyDeclarationIsAccepted(string directive)
    {
        await Assert.That(DrainReader(CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"\""))).IsGreaterThan(0);
    }

    /// <summary>Malformed, undefined, or non-XML-name entries are rejected for either directive.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <param name="entry">The invalid preserve entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", "u:")]
    [Arguments("PreserveElements", ":Wrap")]
    [Arguments("PreserveElements", "u:Bad:Name")]
    [Arguments("PreserveElements", "missing:Wrap")]
    [Arguments("PreserveElements", "u:bad name")]
    [Arguments("PreserveAttributes", "u:")]
    [Arguments("PreserveAttributes", ":Flag")]
    [Arguments("PreserveAttributes", "u:Bad:Name")]
    [Arguments("PreserveAttributes", "missing:Flag")]
    [Arguments("PreserveAttributes", "u:bad name")]
    public async Task InvalidEntriesThrowXmlException(string directive, string entry)
    {
        string markup = CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"{entry}\"");
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Preserve namespace qualification must be declared ignorable on the same element.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <param name="inheritedIgnorable">Whether ignorable status is inherited from the parent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", false)]
    [Arguments("PreserveElements", true)]
    [Arguments("PreserveAttributes", false)]
    [Arguments("PreserveAttributes", true)]
    public async Task PreserveNamespaceMustBeLocallyIgnorable(string directive, bool inheritedIgnorable)
    {
        string markup = inheritedIgnorable
            ? $"""
              <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                    xmlns:u="{UnknownNamespace}" mc:Ignorable="u">
                <t:ProcessContentHost mc:{directive}="u:Wrap" />
              </t:ProcessContentHost>
              """
            : CreateMarkup($"mc:{directive}=\"u:Wrap\"");

        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Duplicate names and conflicting wildcards within one directive scope are rejected.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <param name="entries">The duplicate names or wildcards.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", "u:Item u:Item")]
    [Arguments("PreserveAttributes", "u:Item u:Item")]
    [Arguments("PreserveElements", "u:* u:*")]
    [Arguments("PreserveAttributes", "u:* u:*")]
    [Arguments("PreserveElements", "u:* u:Item")]
    [Arguments("PreserveElements", "u:Item u:*")]
    [Arguments("PreserveAttributes", "u:* u:Flag")]
    [Arguments("PreserveAttributes", "u:Flag u:*")]
    public async Task ConflictingNamesAndWildcardsAreRejected(string directive, string entries)
    {
        string markup = CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"{entries}\"");
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Two prefixes for the same namespace still identify duplicate preserve names.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task NamespaceAliasesStillConflict(string directive)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}" xmlns:{AliasNamespacePrefix}="{UnknownNamespace}"
                                  mc:Ignorable="u" mc:{directive}="u:Item {AliasNamespacePrefix}:Item" />
            """;

        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Element and attribute sets are independent, and the same entry may recur in a child scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectiveSetsAreIndependentAndChildScopesMayRepeatNames()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}" mc:Ignorable="u"
                                  mc:PreserveElements="u:Item" mc:PreserveAttributes="u:Item" mc:ProcessContent="u:Item">
              <t:ProcessContentHost mc:Ignorable="u" mc:PreserveElements="u:Item">
                <u:Item><t:ProcessContentItem Name="{KeptName}" /></u:Item>
              </t:ProcessContentHost>
            </t:ProcessContentHost>
            """;

        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        ProcessContentHost child = (ProcessContentHost)result.Children[0];
        await Assert.That(child.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)child.Children[0]).Name).IsEqualTo(KeptName);
    }

    /// <summary>A locally ignorable supported namespace may appear in a preserve declaration.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task SupportedNamespaceMayBeLocallyIgnorable(string directive)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  mc:Ignorable="t" mc:{directive}="t:ProcessContentItem" />
            """;

        await Assert.That(DrainReader(markup)).IsGreaterThan(0);
    }

    /// <summary>Skipping compatibility processing exposes even malformed preserve values as directives.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task SkipCompatibilityProcessingExposesMalformedDirective(string directive)
    {
        string markup = CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"missing:Bad:Name\"");
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        var hasDirective = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartMember && reader.Member.IsDirective && reader.Member.Name == directive)
            {
                hasDirective = true;
            }
        }

        await Assert.That(hasDirective).IsTrue();
    }

    /// <summary>Malformed preserve values report the physical directive attribute location.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements")]
    [Arguments("PreserveAttributes")]
    public async Task InvalidEntryReportsAttributeCoordinates(string directive)
    {
        string markup = CreateMarkup($"mc:Ignorable=\"u\" mc:{directive}=\"u:Bad:Name\"");
        XmlException error = ReadXmlError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(ErrorAttributeLine);
        await Assert.That(error.LinePosition).IsGreaterThan(0);
    }

    /// <summary>Same-scope preserve validation reports the last attribute location in either source order.</summary>
    /// <param name="directive">The preserve directive name.</param>
    /// <param name="ignorableFirst">Whether the ignorable declaration appears before the preserve directive.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("PreserveElements", false)]
    [Arguments("PreserveElements", true)]
    [Arguments("PreserveAttributes", false)]
    [Arguments("PreserveAttributes", true)]
    public async Task SameScopeValidationReportsLastAttributeLocation(string directive, bool ignorableFirst)
    {
        string attributes = ignorableFirst
            ? $"mc:Ignorable=\"v\"\n                                  mc:{directive}=\"u:Item\""
            : $"mc:{directive}=\"u:Item\"\n                                  mc:Ignorable=\"v\"";
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{UnknownNamespace}" xmlns:v="urn:rpf:preserve:other"
                                  {attributes} />
            """;

        XmlException error = ReadXmlError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(LastAttributeLine);
        await Assert.That(error.LinePosition).IsGreaterThan(0);
    }

    /// <summary>Creates a simple host document with the requested root compatibility attributes.</summary>
    /// <param name="compatibilityAttributes">The compatibility attributes for the root.</param>
    /// <returns>The XML XAML source.</returns>
    private static string CreateMarkup(string compatibilityAttributes) => $"""
        <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                              xmlns:mc="{CompatibilityNamespace}"
                              xmlns:u="{UnknownNamespace}" {compatibilityAttributes} />
        """;

    /// <summary>Loads a markup document through the XML reader and object writer.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The constructed host.</returns>
    private static ProcessContentHost ReadHost(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        return writer.Result as ProcessContentHost
            ?? throw new InvalidOperationException("The XAML object writer did not produce a preserve directive host.");
    }

    /// <summary>Reads all nodes so deferred compatibility errors are observed.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The number of reader advances through the completed document.</returns>
    private static int DrainReader(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        var nodeCount = 0;
        while (!reader.IsEof)
        {
            _ = reader.Read();
            nodeCount++;
        }

        return nodeCount;
    }

    /// <summary>Returns the XML exception for an invalid preserve declaration.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The thrown XML exception.</returns>
    private static XmlException ReadXmlError(string markup)
    {
        try
        {
            using var reader = new XamlXmlReader(
                new StringReader(markup),
                new XamlXmlReaderSettings { ProvideLineInfo = false });
            while (!reader.IsEof)
            {
                _ = reader.Read();
            }
        }
        catch (XmlException error)
        {
            return error;
        }

        throw new InvalidOperationException("The reader did not reject the malformed preserve declaration.");
    }
}
