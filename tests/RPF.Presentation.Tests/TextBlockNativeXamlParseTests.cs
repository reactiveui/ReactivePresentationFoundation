// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public runtime XAML paths covered by the native construction cohort.</summary>
public sealed class TextBlockNativeXamlParseTests
{
    /// <summary>The standard presentation namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The empty text-block markup.</summary>
    private const string EmptyMarkup = $"<TextBlock {NamespaceDeclaration}/>";

    /// <summary>The device-independent height of eighteen typographic points.</summary>
    private const double ConvertedHeight = 24;

    /// <summary>The number of separately loaded graphs sharing cached schema metadata.</summary>
    private const int RepeatedLoadCount = 3;

    /// <summary>Creates an empty text block through the public parser.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptyTextBlockUsesDefaultConstruction()
    {
        object loaded = WpfXamlReader.Parse(EmptyMarkup);

        await Assert.That(loaded).IsTypeOf<TextBlock>();
        var textBlock = (TextBlock)loaded;
        await Assert.That(textBlock.Text).IsEqualTo(string.Empty);
        await Assert.That(double.IsNaN(textBlock.LineHeight)).IsTrue();
        await Assert.That(textBlock.LineStackingStrategy).IsEqualTo(LineStackingStrategy.MaxHeight);
    }

    /// <summary>Converts automatic and unit-bearing heights with both stacking strategies.</summary>
    /// <param name="height">The source line height.</param>
    /// <param name="automatic">Whether the expected height is automatic.</param>
    /// <param name="strategy">The expected stacking strategy.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("Auto", true, LineStackingStrategy.MaxHeight)]
    [Arguments("Auto", true, LineStackingStrategy.BlockLineHeight)]
    [Arguments("18pt", false, LineStackingStrategy.MaxHeight)]
    [Arguments("18pt", false, LineStackingStrategy.BlockLineHeight)]
    public async Task LineHeightAndStackingStrategyConvert(string height, bool automatic, LineStackingStrategy strategy)
    {
        var loaded = (TextBlock)WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration} LineHeight='{height}' LineStackingStrategy='{strategy}'/>");

        await Assert.That(double.IsNaN(loaded.LineHeight)).IsEqualTo(automatic);
        if (!automatic)
        {
            await Assert.That(loaded.LineHeight).IsEqualTo(ConvertedHeight);
        }

        await Assert.That(loaded.LineStackingStrategy).IsEqualTo(strategy);
    }

    /// <summary>Keeps conversion and dependency-property validation failures wrapped by the public parser.</summary>
    /// <param name="property">The property to assign.</param>
    /// <param name="value">The invalid source value.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("LineHeight", "0")]
    [Arguments("LineHeight", "-1")]
    [Arguments("LineHeight", "Infinity")]
    [Arguments("LineHeight", "not-a-length")]
    [Arguments("LineStackingStrategy", "not-a-strategy")]
    [Arguments("LineStackingStrategy", "7")]
    public async Task InvalidLinePropertiesRemainParseErrors(string property, string value)
    {
        await Assert.That(() => WpfXamlReader.Parse($"<TextBlock {NamespaceDeclaration} {property}='{value}'/>"))
            .Throws<XamlParseException>();
    }

    /// <summary>Creates independent graphs on repeated public parses using the shared schema cache.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedParseDoesNotReuseMutableInstances()
    {
        var first = (TextBlock)WpfXamlReader.Parse(EmptyMarkup);
        first.Text = "changed first instance";
        first.LineHeight = ConvertedHeight;

        var second = (TextBlock)WpfXamlReader.Parse(EmptyMarkup);

        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(second.Text).IsEqualTo(string.Empty);
        await Assert.That(double.IsNaN(second.LineHeight)).IsTrue();
    }

    /// <summary>Reuses cached type metadata while each XML reader receives fresh settings and a fresh result.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FreshReaderSettingsKeepIndependentInstancesWithCachedSchema()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType cachedType = schema.GetXamlType(typeof(TextBlock));
        TextBlock? previous = null;
        for (var index = 0; index < RepeatedLoadCount; index++)
        {
            using XamlXmlReader reader = new(new StringReader(EmptyMarkup), schema, new XamlXmlReaderSettings());
            var loaded = (TextBlock)WpfXamlReader.Load(reader);

            await Assert.That(ReferenceEquals(loaded, previous)).IsFalse();
            await Assert.That(loaded.Text).IsEqualTo(string.Empty);
            await Assert.That(schema.GetXamlType(typeof(TextBlock))).IsSameReferenceAs(cachedType);
            loaded.Text = "changed prior result";
            previous = loaded;
        }
    }
}
