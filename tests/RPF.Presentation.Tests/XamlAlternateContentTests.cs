// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies markup compatibility AlternateContent grammar and selection.</summary>
public sealed class XamlAlternateContentTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The runtime fixture namespace.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The namespace used to make an unsupported choice.</summary>
    private const string UnknownNamespace = "urn:rpf:alternate-content:unknown";

    /// <summary>The namespace used by transparent wrappers in AlternateContent.</summary>
    private const string WrapperNamespace = "urn:rpf:alternate-content:wrapper";

    /// <summary>The selected Choice object name.</summary>
    private const string ChoiceName = "choice";

    /// <summary>The selected Fallback object name.</summary>
    private const string FallbackName = "fallback";

    /// <summary>The number of objects exposed by a masked ordinary scope.</summary>
    private const int MaskedScopeCount = 2;

    /// <summary>The line containing a fallback child attribute.</summary>
    private const int FallbackAttributeLine = 4;

    /// <summary>A known Choice is selected and its content is constructed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupportedChoiceIsSelected()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t"><t:ProcessContentItem Name="choice" /></mc:Choice><mc:Fallback><t:ProcessContentItem Name="fallback" /></mc:Fallback></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(ChoiceName);
    }

    /// <summary>An unsupported Choice is skipped and the fallback is constructed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedChoiceUsesFallback()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent><mc:Choice Requires="u"><t:ProcessContentItem Name="ignored" /></mc:Choice><mc:Fallback><t:ProcessContentItem Name="fallback" /></mc:Fallback></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(FallbackName);
    }

    /// <summary>Only the first supported Choice is selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultipleKnownChoicesSelectOnlyTheFirst()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent>
              <mc:Choice Requires="t">
              <t:ProcessContentItem Name="first" />
              </mc:Choice>
              <mc:Choice Requires="t">
              <t:ProcessContentItem Name="second" />
              </mc:Choice>
              <mc:Fallback>
              <t:ProcessContentItem Name="fallback" />
              </mc:Fallback>
              </mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(1);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("first");
    }

    /// <summary>A nested AlternateContent block inside the selected Choice is processed recursively.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedAlternateContentInsideSelectedChoiceIsProcessed()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent>
              <mc:Choice Requires="t">
              <mc:AlternateContent>
              <mc:Choice Requires="u">
              <t:ProcessContentItem Name="nested-choice" />
              </mc:Choice>
              <mc:Fallback>
              <t:ProcessContentItem Name="nested-fallback" />
              </mc:Fallback>
              </mc:AlternateContent>
              </mc:Choice>
              </mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("nested-fallback");
    }

    /// <summary>An empty Choice is valid and, when known, prevents the fallback from being used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySupportedChoiceStillBlocksFallback()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" /><mc:Fallback><t:ProcessContentItem Name="fallback" /></mc:Fallback></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(0);
    }

    /// <summary>An empty unsupported Choice permits a later fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyUnsupportedChoiceAllowsFallback()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent><mc:Choice Requires="u" /><mc:Fallback><t:ProcessContentItem Name="fallback" /></mc:Fallback></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(FallbackName);
    }

    /// <summary>AlternateContent without a Choice is invalid, including a physically empty element.</summary>
    /// <param name="content">The AlternateContent element source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("<mc:Fallback />")]
    public async Task AlternateContentRequiresAChoice(string content)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent>{content}</mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Choice and Fallback are only valid as direct AlternateContent children.</summary>
    /// <param name="child">The compatibility child source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<mc:Choice Requires=\"t\" />")]
    [Arguments("<mc:Fallback />")]
    public async Task ChoiceAndFallbackOutsideAlternateContentAreInvalid(string child)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              {child}
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Ordinary children and nested AlternateContent cannot appear directly inside AlternateContent.</summary>
    /// <param name="child">The invalid child source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<t:ProcessContentItem Name=\"ordinary\" />")]
    [Arguments("<mc:AlternateContent><mc:Choice Requires=\"t\" /></mc:AlternateContent>")]
    public async Task InvalidDirectAlternateContentChildIsRejected(string child)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" />{child}</mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>An empty Ignorable directive on an ordinary child creates a scope that exposes it from AlternateContent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyIgnorableOnOrdinaryChildAllowsItThroughAlternateContent()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><t:ProcessContentItem Name="exposed" mc:Ignorable="" /><mc:Choice Requires="t"><t:ProcessContentItem Name="choice" /></mc:Choice></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(result.Children.Count).IsEqualTo(MaskedScopeCount);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo("exposed");
        await Assert.That(((ProcessContentItem)result.Children[1]).Name).IsEqualTo(ChoiceName);
    }

    /// <summary>MustUnderstand on an ordinary child does not create the scope that can expose it from AlternateContent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MustUnderstandDoesNotAllowOrdinaryChildThroughAlternateContent()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><t:ProcessContentItem Name="rejected" mc:MustUnderstand="t" /><mc:Choice Requires="t" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>A fallback must follow a Choice and may occur only once.</summary>
    /// <param name="children">The AlternateContent child sequence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<mc:Fallback /><mc:Choice Requires=\"t\" />")]
    [Arguments("<mc:Choice Requires=\"u\" /><mc:Fallback /><mc:Fallback />")]
    [Arguments("<mc:Choice Requires=\"u\" /><mc:Fallback /><mc:Choice Requires=\"t\" />")]
    public async Task FallbackOrderingAndMultiplicityAreValidated(string children)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent>{children}</mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Requires must contain nonempty, space-separated prefix values.</summary>
    /// <param name="requires">The Requires attribute value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("t:")]
    [Arguments("missing:Name")]
    public async Task InvalidRequiresValueIsRejected(string requires)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="{requires}" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Requires must be present on every Choice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingRequiresIsRejected()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>A later Choice validates empty Requires even after an earlier Choice was selected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedChoiceDoesNotHideLaterEmptyRequiresError()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" /><mc:Choice Requires="" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>A selected Choice suppresses resolution and validation of later Requires prefixes.</summary>
    /// <param name="requires">The later Choice prefix list.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing:Name")]
    [Arguments("   ")]
    public async Task SelectedChoiceSkipsLaterRequiresValidation(string requires)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" /><mc:Choice Requires="{requires}" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings { ProvideLineInfo = true });
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }

        await Assert.That(reader.IsEof).IsTrue();
    }

    /// <summary>A Choice rejects ordinary attributes while allowing compatibility attributes.</summary>
    /// <param name="attributes">The additional Choice attributes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Name=\"bad\"")]
    [Arguments("mc:Unknown=\"bad\"")]
    public async Task ChoiceRejectsNonCompatibilityAttributes(string attributes)
    {
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" {attributes} /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>A Fallback rejects ordinary attributes while allowing compatibility attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackRejectsOrdinaryAttributeAtItsSourceLine()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent>
                <mc:Choice Requires="u" />
                <mc:Fallback Name="bad" />
              </mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        XmlException error = ReadError(markup);
        await Assert.That(error.LineNumber).IsEqualTo(FallbackAttributeLine);
    }

    /// <summary>Markup compatibility attributes on Choice and Fallback are consumed as compatibility metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibilityAttributesOnChoiceAndFallbackAreAllowed()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t" mc:Ignorable="u"><t:ProcessContentItem Name="choice" /></mc:Choice><mc:Fallback mc:Ignorable="u" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(ChoiceName);
    }

    /// <summary>Namespace declarations on Choice and Fallback count as exposed attributes and are rejected.</summary>
    /// <param name="choice">Whether to place the namespace declaration on Choice.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task NamespaceDeclarationOnChoiceOrFallbackIsRejected(bool choice)
    {
        string child = choice
            ? "<mc:Choice Requires=\"t\" xmlns:extra=\"urn:rpf:extra\" />"
            : "<mc:Choice Requires=\"u\" /><mc:Fallback xmlns:extra=\"urn:rpf:extra\" />";
        string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent>{child}</mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(() => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Unknown attributes and malformed markup-compatibility subtrees in skipped Choices are not parsed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkippedChoiceDoesNotParseItsDescendants()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{UnknownNamespace}">
              <mc:AlternateContent>
              <mc:Choice Requires="u">
              <t:ProcessContentItem Name="unused" Extra="bad" />
              <mc:AlternateContent />
              </mc:Choice>
              <mc:Fallback>
              <t:ProcessContentItem Name="fallback" />
              </mc:Fallback>
              </mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(FallbackName);
    }

    /// <summary>A declared transparent wrapper forwards AlternateContent children into the enclosing grammar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWrapperForwardsChoiceAndFallback()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{WrapperNamespace}" xmlns:v="{UnknownNamespace}"
              mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <mc:AlternateContent><u:Wrap><mc:Choice Requires="v" /></u:Wrap><u:Wrap><mc:Fallback><t:ProcessContentItem Name="fallback" /></mc:Fallback></u:Wrap></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        ProcessContentHost result = ReadHost(markup);
        await Assert.That(((ProcessContentItem)result.Children[0]).Name).IsEqualTo(FallbackName);
    }

    /// <summary>An ordinary child remains invalid when introduced through a transparent wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWrapperDoesNotPermitOrdinaryAlternateContentChild()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}" xmlns:u="{WrapperNamespace}" mc:Ignorable="u" mc:ProcessContent="u:Wrap">
              <mc:AlternateContent><u:Wrap><t:ProcessContentItem Name="bad" /></u:Wrap><mc:Choice Requires="t" /></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        await Assert.That(static () => DrainReader(markup)).Throws<XmlException>();
    }

    /// <summary>Disabling compatibility processing exposes compatibility elements as ordinary reader nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipModeExposesAlternateContentAndChoiceNodes()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}">
              <mc:AlternateContent><mc:Choice Requires="t"><t:ProcessContentItem Name="choice" /></mc:Choice></mc:AlternateContent>
            </t:ProcessContentHost>
            """;
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        bool foundAlternateContent = false;
        bool foundChoice = false;
        while (!reader.IsEof)
        {
            _ = reader.Read();
            if (reader.NodeType == XamlNodeType.StartObject && reader.Type.Name == "AlternateContent")
            {
                foundAlternateContent = true;
            }
            else if (reader.NodeType == XamlNodeType.StartObject && reader.Type.Name == "Choice")
            {
                foundChoice = true;
            }
        }

        await Assert.That(foundAlternateContent).IsTrue();
        await Assert.That(foundChoice).IsTrue();
    }

    /// <summary>Loads markup through the XML reader and XAML object writer.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The constructed host.</returns>
    private static ProcessContentHost ReadHost(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings());
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        return writer.Result as ProcessContentHost
            ?? throw new InvalidOperationException("The XAML object writer did not produce a process-content host.");
    }

    /// <summary>Reads all nodes so deferred compatibility errors are observed.</summary>
    /// <param name="markup">The XML XAML source.</param>
    private static void DrainReader(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings { ProvideLineInfo = true });
        while (!reader.IsEof)
        {
            _ = reader.Read();
        }
    }

    /// <summary>Reads an invalid document and retains its XML error.</summary>
    /// <param name="markup">The XML XAML document.</param>
    /// <returns>The compatibility exception.</returns>
    private static XmlException ReadError(string markup)
    {
        try
        {
            DrainReader(markup);
        }
        catch (XmlException error)
        {
            return error;
        }

        throw new InvalidOperationException("The invalid compatibility declaration was accepted.");
    }
}
