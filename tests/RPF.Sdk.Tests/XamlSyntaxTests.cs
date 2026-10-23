// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Text.Json;

namespace RPF.Sdk.Tests;

/// <summary>Checks the string quoting and source diagnostics shared by every emitter.</summary>
public sealed class XamlSyntaxTests
{
    /// <summary>The page file named in diagnostics.</summary>
    private const string PageFile = "Page.xaml";

    /// <summary>The diagnostic used when a property must contain one element.</summary>
    private const string OneChildMessage = "One child.";

    /// <summary>The highest UTF-16 code unit compared against the JSON serializer.</summary>
    private const int LastComparedCharacter = 0x3FF;

    /// <summary>The line of the second row in the diagnostic samples.</summary>
    private const int SecondLine = 2;

    /// <summary>The column where the first attribute of the indented sample element starts.</summary>
    private const int AttributeColumn = 9;

    /// <summary>Quotes every single UTF-16 code unit exactly as the JSON serializer does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuoteMatchesJsonSerializerForEveryCodeUnit()
    {
        var differences = new StringBuilder();
        for (var unit = 0; unit <= LastComparedCharacter; unit++)
        {
            var value = ((char)unit).ToString();
            if (XamlSyntax.Quote(value) != JsonSerializer.Serialize(value))
            {
                _ = differences.Append(unit.ToString("X4", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
            }
        }

        await Assert.That(differences.ToString()).IsEqualTo(string.Empty);
    }

    /// <summary>Quotes whole strings, including escaped, mixed, surrogate and empty values, exactly as the JSON serializer does.</summary>
    /// <param name="value">The text to quote.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("plain text 123")]
    [Arguments("{Binding Path=Name, Mode=TwoWay}")]
    [Arguments("a<b>c&d'e\"f+g`h\\i")]
    [Arguments("tab\there\r\nnew line")]
    [Arguments("café € 😀 中文")]
    [Arguments("unpaired \ud83d surrogate")]
    [Arguments("delete\u007fcharacter")]
    public async Task QuoteMatchesJsonSerializerForText(string value)
    {
        await Assert.That(XamlSyntax.Quote(value)).IsEqualTo(JsonSerializer.Serialize(value));
    }

    /// <summary>Removes the escaped-markup prefix before quoting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuoteEscapedMarkupStringDropsTheEscapePrefix()
    {
        await Assert.That(XamlSyntax.QuoteEscapedMarkupString("{}{0:N2}")).IsEqualTo(XamlSyntax.Quote("{0:N2}"));
        await Assert.That(XamlSyntax.QuoteEscapedMarkupString("plain")).IsEqualTo(XamlSyntax.Quote("plain"));
    }

    /// <summary>Reports the first attribute of a property element at its own source position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectAttributesReportsTheFirstAttributePosition()
    {
        var syntax = new XamlSyntax(PageFile);
        var root = XamlDocument.Parse("<Root>\n  <Item First=\"1\" Second=\"2\" />\n</Root>");

        var failure = await Assert.That(() => syntax.RejectAttributes(root.Elements()[0], "No attributes.")).Throws<InvalidDataException>();

        await Assert.That(failure?.Message).IsEqualTo($"{PageFile}({SecondLine},{AttributeColumn}): error RPF1001: No attributes.");
    }

    /// <summary>Accepts an element with no attributes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectAttributesAcceptsAnElementWithoutAttributes()
    {
        var syntax = new XamlSyntax(PageFile);
        var root = XamlDocument.Parse("<Root xmlns:x=\"urn:x\" />");

        syntax.RejectAttributes(root, "No attributes.");

        await Assert.That(root.Attributes().Length).IsEqualTo(0);
    }

    /// <summary>Returns the only child element and reports every other count at the container.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SingleChildRequiresExactlyOneElement()
    {
        var syntax = new XamlSyntax(PageFile);
        var one = XamlDocument.Parse("<P><A /></P>");
        var none = XamlDocument.Parse("<P>text</P>");
        var two = XamlDocument.Parse("<P><A /><B /></P>");

        await Assert.That(syntax.SingleChild(one, OneChildMessage).Name.LocalName).IsEqualTo("A");
        await Assert.That(() => syntax.SingleChild(none, OneChildMessage)).Throws<InvalidDataException>();
        await Assert.That(() => syntax.SingleChild(two, OneChildMessage)).Throws<InvalidDataException>();
    }
}
