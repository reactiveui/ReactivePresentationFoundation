// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that visible XML whitespace scopes control text exposed through hidden compatibility wrappers.</summary>
public sealed class XamlCompatibilityWhitespaceTests
{
    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The XAML namespace used by test fixture types.</summary>
    private const string FixtureNamespace = "clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests";

    /// <summary>The ignorable namespace used by transparent wrappers.</summary>
    private const string WrapperNamespace = "urn:rpf:xml-space-wrapper";

    /// <summary>The whitespace-only content used to distinguish scanner modes.</summary>
    private const string Spaces = "   ";

    /// <summary>The normalized text separated by one XML whitespace run.</summary>
    private const string NormalizedPair = "one two";

    /// <summary>The text produced when WPF discards a separate whitespace-only chunk.</summary>
    private const string JoinedPair = "onetwo";

    /// <summary>Ignores document whitespace outside the root even when the default mode preserves it.</summary>
    /// <param name="preserveSpace">Whether reader settings preserve whitespace.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DocumentWhitespaceDoesNotBecomeRootContent(bool preserveSpace)
    {
        const string markup = $" \n<t:ProcessContentHost xmlns:t=\"{FixtureNamespace}\" /> \n";
        using var reader = new XamlXmlReader(new StringReader(markup), new XamlXmlReaderSettings { XmlSpacePreserve = preserveSpace });
        bool foundRoot = false;
        bool foundWhitespace = false;
        while (reader.Read())
        {
            foundRoot |= reader.NodeType == XamlNodeType.StartObject && reader.Type.UnderlyingType == typeof(ProcessContentHost);
            foundWhitespace |= reader.NodeType == XamlNodeType.Value && reader.Value is string text && string.IsNullOrWhiteSpace(text);
        }

        await Assert.That(foundRoot).IsTrue();
        await Assert.That(foundWhitespace).IsFalse();
    }

    /// <summary>Preserves whitespace-only text despite a hidden wrapper resetting physical XML mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenDefaultWrapperKeepsWhitespaceOnlyContent()
    {
        const string markup = $"""
            <t:CompatibilityTextHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
                xmlns:u="{WrapperNamespace}" mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                xml:space="preserve"><u:Wrap xml:space="default">{Spaces}</u:Wrap></t:CompatibilityTextHost>
            """;

        await Assert.That(ReadTextValues(markup)).Contains(Spaces);
    }

    /// <summary>Ignores whitespace overrides on hidden AlternateContent wrappers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlternateContentKeepsVisiblePreserveMode()
    {
        const string markup = $"""
            <t:CompatibilityTextHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
              xml:space="preserve"><mc:AlternateContent xml:space="default"><mc:Choice Requires="t">{Spaces}</mc:Choice></mc:AlternateContent></t:CompatibilityTextHost>
            """;

        await Assert.That(ReadTextValues(markup)).Contains(Spaces);
    }

    /// <summary>Keeps visible default mode when a hidden AlternateContent wrapper preserves physical spaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlternateContentKeepsVisibleDefaultMode()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xmlns:mc="{CompatibilityNamespace}"
              xml:space="default"><mc:AlternateContent xml:space="preserve"><mc:Choice Requires="t">alpha   beta</mc:Choice></mc:AlternateContent></t:ProcessContentHost>
            """;

        await Assert.That(ReadTextValues(markup)).Contains("alpha beta");
    }

    /// <summary>Preserves content according to the visible parent when the hidden wrapper says default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisiblePreserveOverridesHiddenWrapperDefault()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="preserve"><u:Wrap xml:space="default">alpha   beta</u:Wrap></t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains("alpha   beta");
    }

    /// <summary>Normalizes content according to the visible parent when the hidden wrapper says preserve.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleDefaultOverridesHiddenWrapperPreserve()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="default">
              <u:Wrap xml:space="preserve">alpha   beta</u:Wrap>
            </t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains("alpha beta");
    }

    /// <summary>Inherits visible parent whitespace through a wrapper and honors a visible child override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleNestedInheritanceAndOverrideRemainScoped()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="preserve">
              <u:Wrap xml:space="default">
                <t:ProcessContentHost>inherit   text</t:ProcessContentHost>
                <t:ProcessContentHost xml:space="default">child   override</t:ProcessContentHost>
              </u:Wrap>
            </t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains("inherit   text");
        await Assert.That(values).Contains("child override");
    }

    /// <summary>Preserves text inside a collection property element through a hidden default wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyElementUsesVisibleWhitespaceScope()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
              xml:space="preserve"><t:ProcessContentHost.Children><u:Wrap xml:space="default">property   text</u:Wrap></t:ProcessContentHost.Children></t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains("property   text");
    }

    /// <summary>Restores the visible preserve scope after empty wrappers and nested visible overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyAndSiblingScopesRestoreVisibleWhitespace()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="preserve">
              <u:Wrap xml:space="default" />
              <t:ProcessContentHost xml:space="default">nested   text</t:ProcessContentHost>later   sibling</t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains("nested text");
        await Assert.That(values).Contains("later   sibling");
    }

    /// <summary>Applies WPF chunk accumulation to whitespace exposed by a hidden default wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenDefaultWrapperWhitespaceSeparatesAdjacentText()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="default">
              one<u:Wrap xml:space="default"> </u:Wrap>two
            </t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains(JoinedPair);
    }

    /// <summary>Applies WPF chunk accumulation in the visible default scope despite a hidden preserve wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HiddenPreserveWrapperWhitespaceUsesVisibleDefault()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="default">
              one<u:Wrap xml:space="preserve"> </u:Wrap>two
            </t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains(JoinedPair);
    }

    /// <summary>Retains ordinary visible text spacing without a transparent wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryTextSpacingRemainsIntact()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}" xml:space="default">
              one two
            </t:ProcessContentHost>
            """;

        List<string> values = ReadTextValues(markup);

        await Assert.That(values).Contains(NormalizedPair);
    }

    /// <summary>Exposes wrapper and text nodes when compatibility processing is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipCompatibilityProcessingKeepsWrapperAndItsWhitespaceScope()
    {
        const string markup = $"""
            <t:ProcessContentHost xmlns:t="{FixtureNamespace}"
                                  xmlns:mc="{CompatibilityNamespace}"
                                  xmlns:u="{WrapperNamespace}"
                                  mc:Ignorable="u" mc:ProcessContent="u:Wrap"
                                  xml:space="default">
              <u:Wrap xml:space="preserve">alpha   beta</u:Wrap>
            </t:ProcessContentHost>
            """;
        using var reader = new XamlXmlReader(
            new StringReader(markup),
            new XamlXmlReaderSettings { SkipXmlCompatibilityProcessing = true });
        List<string> values = [];
        bool sawWrapper = false;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject && reader.Type.Name == "Wrap")
            {
                sawWrapper = true;
            }
            else if (reader.NodeType == XamlNodeType.Value && reader.Value is string value)
            {
                values.Add(value);
            }
        }

        await Assert.That(sawWrapper).IsTrue();
        await Assert.That(values).Contains("alpha   beta");
    }

    /// <summary>Reads surfaced XAML string values without invoking object conversion.</summary>
    /// <param name="markup">The XML XAML source.</param>
    /// <returns>The string values produced by the reader.</returns>
    private static List<string> ReadTextValues(string markup)
    {
        using var reader = new XamlXmlReader(new StringReader(markup));
        List<string> values = [];
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.Value && reader.Value is string value)
            {
                values.Add(value);
            }
        }

        return values;
    }
}
