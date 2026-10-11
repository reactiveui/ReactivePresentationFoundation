// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks passive import of list content in rich XAML.</summary>
[NotInParallel]
public sealed class RichXamlListTests
{
    /// <summary>Nested list elements and their marker properties survive full-document import.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadsNestedList()
    {
        const int startIndex = 4;
        const int itemCount = 2;
        const double markerOffset = 12;
        const string markup = """
            <Section xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <List MarkerStyle="Decimal" MarkerOffset="12" StartIndex="4">
                <ListItem TextAlignment="Center"><Paragraph>First</Paragraph>
                  <List MarkerStyle="None" MarkerOffset="Auto"><ListItem><Paragraph>Nested</Paragraph></ListItem></List>
                </ListItem>
                <ListItem><Paragraph>Last</Paragraph></ListItem>
              </List>
            </Section>
            """;
        var document = Load(markup);
        var list = (List)document.Blocks.FirstBlock;
        var nested = (List)list.ListItems.FirstListItem.Blocks.LastBlock;
        var paragraph = (Paragraph)list.ListItems.FirstListItem.Blocks.FirstBlock;
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
        await Assert.That(list.MarkerOffset).IsEqualTo(markerOffset);
        await Assert.That(list.StartIndex).IsEqualTo(startIndex);
        await Assert.That(list.ListItems.Count).IsEqualTo(itemCount);
        await Assert.That(list.ListItems.FirstListItem.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(paragraph.ReadLocalValue(Block.TextAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.None);
        await Assert.That(double.IsNaN(nested.MarkerOffset)).IsTrue();
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("First\r\nNested\r\nLast\r\n");
    }

    /// <summary>Rejects unsupported children before replacing the target document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsInvalidListChildAtomically()
    {
        const string markup = """
            <List xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Paragraph>Invalid</Paragraph></List>
            """;
        var document = new FlowDocument(new Paragraph(new Run("original")));
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        await using var input = OpenMarkup(markup);
        await Assert.That(() => range.Load(input, DataFormats.Xaml)).Throws<NotSupportedException>();
        await Assert.That(range.Text).Contains("original");
    }

    /// <summary>Full-document XAML transfers preserve nested lists and marker properties.</summary>
    /// <param name="format">The rich XAML format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Xaml")]
    [Arguments("XamlPackage")]
    public async Task RoundTripsNestedList(string format)
    {
        const int startIndex = 4;
        const double markerOffset = 12;
        var item = new ListItem(new Paragraph(new Run("First"))) { TextAlignment = TextAlignment.Center };
        item.Blocks.Add(new Paragraph(new Run("Override")) { TextAlignment = TextAlignment.Left });
        item.Blocks.Add(new List(new ListItem(new Paragraph(new Run("Nested")))) { MarkerStyle = TextMarkerStyle.None, MarkerOffset = double.NaN });
        var list = new List(item) { MarkerStyle = TextMarkerStyle.Decimal, MarkerOffset = markerOffset, StartIndex = startIndex, Padding = new(markerOffset, 0, markerOffset, 0) };
        var source = new FlowDocument(new Section(list));
        await using var stream = new MemoryStream();
        new TextRange(source.ContentStart, source.ContentEnd).Save(stream, format);
        stream.Position = 0;
        var target = new FlowDocument(new Paragraph());
        new TextRange(target.ContentStart, target.ContentEnd).Load(stream, format);
        var section = (Section)target.Blocks.FirstBlock;
        var restored = (List)section.Blocks.FirstBlock;
        var nested = (List)restored.ListItems.FirstListItem.Blocks.LastBlock;
        var restoredItem = restored.ListItems.FirstListItem;
        var restoredParagraph = (Paragraph)restoredItem.Blocks.FirstBlock;
        var explicitParagraph = (Paragraph)restoredItem.Blocks[1];
        await Assert.That(restored.MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
        await Assert.That(restored.MarkerOffset).IsEqualTo(markerOffset);
        await Assert.That(restored.StartIndex).IsEqualTo(startIndex);
        await Assert.That(restored.Padding).IsEqualTo(new(markerOffset, 0, markerOffset, 0));
        await Assert.That(restoredItem.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(restoredParagraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        await Assert.That(restoredParagraph.ReadLocalValue(Block.TextAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        restoredItem.TextAlignment = TextAlignment.Right;
        await Assert.That(restoredParagraph.TextAlignment).IsEqualTo(TextAlignment.Right);
        await Assert.That(explicitParagraph.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.None);
        await Assert.That(double.IsNaN(nested.MarkerOffset)).IsTrue();
        await Assert.That(new TextRange(target.ContentStart, target.ContentEnd).Text).IsEqualTo("First\r\nOverride\r\nNested\r\n");
    }

    /// <summary>Loads a complete XAML fragment into an empty document.</summary>
    /// <param name="markup">The serialized fragment.</param>
    /// <returns>The populated document.</returns>
    private static FlowDocument Load(string markup)
    {
        var document = new FlowDocument(new Paragraph());
        using var input = OpenMarkup(markup);
        new TextRange(document.ContentStart, document.ContentEnd).Load(input, DataFormats.Xaml);
        return document;
    }

    /// <summary>Encodes an input fragment as a readable stream.</summary>
    /// <param name="markup">The serialized fragment.</param>
    /// <returns>The encoded stream.</returns>
    private static MemoryStream OpenMarkup(string markup) => new(Encoding.UTF8.GetBytes(markup));
}
