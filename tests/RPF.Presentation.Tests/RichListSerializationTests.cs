// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that lists survive the XAML and RTF transfer formats with every marker style, start index and nesting.</summary>
public sealed class RichListSerializationTests
{
    /// <summary>The number of items of the lists of the tests.</summary>
    private const int Pair = 2;

    /// <summary>The start index of the lists of the tests.</summary>
    private const int Start = 3;

    /// <summary>Every marker style of the framework with the format that carries it.</summary>
    /// <returns>The marker styles.</returns>
    public static IEnumerable<(string Format, TextMarkerStyle Style)> Styles()
    {
        foreach (var format in new[] { DataFormats.Xaml, DataFormats.Rtf })
        {
            foreach (var style in Enum.GetValues<TextMarkerStyle>())
            {
                yield return (format, style);
            }
        }
    }

    /// <summary>The marker style and the start index of a list survive a round trip.</summary>
    /// <param name="format">The format.</param>
    /// <param name="style">The marker style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Styles))]
    public async Task EveryMarkerStyleSurvivesARoundTrip(string format, TextMarkerStyle style)
    {
        var list = new List(new ListItem(new Paragraph(new Run("One")))) { MarkerStyle = style, StartIndex = Start };
        list.ListItems.Add(new(new Paragraph(new Run("Two"))));
        var restored = FindList(RoundTrip(WithAfter(list), format));

        await Assert.That(restored.MarkerStyle).IsEqualTo(style);
        await Assert.That(restored.StartIndex).IsEqualTo(Start);
        await Assert.That(restored.ListItems.Count).IsEqualTo(Pair);
    }

    /// <summary>Nested lists keep their own marker styles at every level.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Xaml")]
    [Arguments("Rich Text Format")]
    public async Task NestedListsKeepTheirMarkerStyles(string format)
    {
        var inner = new List(new ListItem(new Paragraph(new Run("Inner")))) { MarkerStyle = TextMarkerStyle.Square };
        var item = new ListItem(new Paragraph(new Run("Outer")));
        item.Blocks.Add(inner);
        var outer = new List(item) { MarkerStyle = TextMarkerStyle.UpperRoman };
        var restored = FindList(RoundTrip(new(outer), format));
        var nested = (List)restored.ListItems[0].Blocks.LastBlock!;

        await Assert.That(restored.MarkerStyle).IsEqualTo(TextMarkerStyle.UpperRoman);
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.Square);
        await Assert.That(new TextRange(nested.ListItems[0].Blocks.FirstBlock!.ContentStart, nested.ListItems[0].Blocks.FirstBlock!.ContentEnd).Text).IsEqualTo("Inner");
    }

    /// <summary>The marker offset of a list survives the XAML format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheMarkerOffsetSurvivesXaml()
    {
        const double offset = 14;
        var list = new List(new ListItem(new Paragraph(new Run("One")))) { MarkerOffset = offset };
        var restored = FindList(RoundTrip(new(list), DataFormats.Xaml));

        await Assert.That(restored.MarkerOffset).IsEqualTo(offset);
    }

    /// <summary>Creates a document with a list and a paragraph after it.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The document.</returns>
    private static FlowDocument WithAfter(List list)
    {
        var document = new FlowDocument(list);
        document.Blocks.Add(new Paragraph(new Run("After")));
        return document;
    }

    /// <summary>Writes a document in a format and reads it into a new document.</summary>
    /// <param name="source">The document.</param>
    /// <param name="format">The format.</param>
    /// <returns>The restored document.</returns>
    private static FlowDocument RoundTrip(FlowDocument source, string format)
    {
        using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, format);
        stream.Position = 0;
        var target = new FlowDocument(new Paragraph());
        new TextRange(target.ContentStart, target.ContentEnd).Load(stream, format);
        return target;
    }

    /// <summary>Finds the first list of a document, also inside sections.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The list.</returns>
    private static List FindList(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is List list)
            {
                return list;
            }

            if (block is Section { Blocks.FirstBlock: List inner })
            {
                return inner;
            }
        }

        throw new InvalidOperationException("The document holds no list.");
    }
}
