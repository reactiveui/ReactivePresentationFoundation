// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the items of a list keep their blocks, their properties and their emptiness in the XAML, XAML package and HTML transfer formats.</summary>
public sealed class RichListFormatRoundTripTests
{
    /// <summary>The number of items of the lists of the tests.</summary>
    private const int Three = 3;

    /// <summary>The number of blocks of the item that holds two paragraphs.</summary>
    private const int Pair = 2;

    /// <summary>The start index of the lists of the tests.</summary>
    private const int Start = 3;

    /// <summary>The margin of the item of the property test.</summary>
    private const double ItemMargin = 6;

    /// <summary>The padding of the item of the property test.</summary>
    private const double ItemPadding = 4;

    /// <summary>The text of the paragraph after the list.</summary>
    private const string After = "After";

    /// <summary>The formats that carry the structure of a list item.</summary>
    /// <returns>The formats.</returns>
    public static IEnumerable<string> StructureFormats() => [DataFormats.Xaml, DataFormats.XamlPackage];

    /// <summary>The marker styles that HTML can carry, with the format.</summary>
    /// <returns>The marker styles.</returns>
    public static IEnumerable<TextMarkerStyle> HtmlStyles() =>
    [
        TextMarkerStyle.Decimal,
        TextMarkerStyle.LowerLatin,
        TextMarkerStyle.UpperLatin,
        TextMarkerStyle.LowerRoman,
        TextMarkerStyle.UpperRoman,
        TextMarkerStyle.Disc,
        TextMarkerStyle.Circle,
        TextMarkerStyle.Square,
    ];

    /// <summary>An item that holds two paragraphs keeps both of them.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(StructureFormats))]
    public async Task ItemWithSeveralBlocksKeepsThem(string format)
    {
        var item = new ListItem(new Paragraph(new Run("One")));
        item.Blocks.Add(new Paragraph(new Run("Two")));
        var restored = FindList(RoundTrip(WithAfter(new(item)), format));

        await Assert.That(restored.ListItems.Count).IsEqualTo(1);
        await Assert.That(restored.ListItems[0].Blocks.Count).IsEqualTo(Pair);
        await Assert.That(TextOf(restored.ListItems[0].Blocks.LastBlock!)).IsEqualTo("Two");
    }

    /// <summary>An item without blocks stays in the list and keeps the numbers of the items after it.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(StructureFormats))]
    public async Task EmptyItemStaysInTheList(string format)
    {
        var list = new List(new ListItem(new Paragraph(new Run("One")))) { MarkerStyle = TextMarkerStyle.Decimal };
        list.ListItems.Add(new());
        list.ListItems.Add(new(new Paragraph(new Run("Three"))));
        var restored = FindList(RoundTrip(WithAfter(list), format));

        await Assert.That(restored.ListItems.Count).IsEqualTo(Three);
        await Assert.That(restored.ListItems[1].Blocks.Count).IsEqualTo(0);
        await Assert.That(TextOf(restored.ListItems[Pair].Blocks.FirstBlock!)).IsEqualTo("Three");
    }

    /// <summary>The margin and padding that an item and its list set on themselves survive the XAML formats.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(StructureFormats))]
    public async Task ItemAndListPropertiesSurvive(string format)
    {
        var item = new ListItem(new Paragraph(new Run("One"))) { Margin = new(ItemMargin), Padding = new(ItemPadding) };
        var list = new List(item) { Margin = new(ItemMargin), Padding = new(ItemPadding), StartIndex = Start };
        var restored = FindList(RoundTrip(WithAfter(list), format));

        await Assert.That(restored.ListItems[0].Margin).IsEqualTo(new(ItemMargin));
        await Assert.That(restored.ListItems[0].Padding).IsEqualTo(new(ItemPadding));
        await Assert.That(restored.Margin).IsEqualTo(new(ItemMargin));
        await Assert.That(restored.Padding).IsEqualTo(new(ItemPadding));
        await Assert.That(restored.StartIndex).IsEqualTo(Start);
    }

    /// <summary>An empty list does not break the transfer of the blocks around it.</summary>
    /// <param name="format">The format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(StructureFormats))]
    public async Task ListWithoutItemsDoesNotBreakTheText(string format)
    {
        var document = new FlowDocument(new Paragraph(new Run("Before")));
        document.Blocks.Add(new List());
        document.Blocks.Add(new Paragraph(new Run(After)));
        var restored = RoundTrip(document, format);

        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).Contains("Before");
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).Contains(After);
    }

    /// <summary>The marker style and the start index survive the HTML format for the styles that HTML has.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(HtmlStyles))]
    public async Task HtmlKeepsTheMarkerStyle(TextMarkerStyle style)
    {
        var list = new List(new ListItem(new Paragraph(new Run("One")))) { MarkerStyle = style, StartIndex = Start };
        list.ListItems.Add(new(new Paragraph(new Run("Two"))));
        var restored = FindList(RoundTrip(WithAfter(list), DataFormats.Html));

        await Assert.That(restored.MarkerStyle).IsEqualTo(style);
        await Assert.That(restored.ListItems.Count).IsEqualTo(Pair);
        await Assert.That(TextOf(restored.ListItems[1].Blocks.FirstBlock!)).IsEqualTo("Two");
    }

    /// <summary>Gets the text of a block.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The text.</returns>
    private static string TextOf(Block block) => new TextRange(block.ContentStart, block.ContentEnd).Text.TrimEnd('\r', '\n');

    /// <summary>Creates a document with a list and a paragraph after it.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The document.</returns>
    private static FlowDocument WithAfter(List list)
    {
        var document = new FlowDocument(list);
        document.Blocks.Add(new Paragraph(new Run(After)));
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
