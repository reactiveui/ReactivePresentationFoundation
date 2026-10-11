// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Xml.Linq;

namespace RPF.Presentation.Tests;

/// <summary>Protects root-only clipboard semantics through public rich document interchange.</summary>
public sealed class TextBlockSectionPasteCodecTests
{
    /// <summary>The framework namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The text of the complete nested paragraph.</summary>
    private const string ContentParagraph = "content\r\n";

    /// <summary>Uses the root attribute to choose exact inserted text and emitted clipboard markup.</summary>
    /// <param name="trailing">Whether the final paragraph break belongs to the selection.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RootMarkerControlsPasteBoundaryAndXamlEmission(bool trailing)
    {
        var document = new FlowDocument(new Paragraph(new Run("XY")));
        TextPointer caret = DocumentTextPositions.AtTextOffset(document, 1);
        TextRange inserted = new(caret, caret);
        string payload = $"<Section {NamespaceDeclaration} HasTrailingParagraphBreakOnPaste='{trailing}'><Paragraph>A</Paragraph><Paragraph>B</Paragraph></Section>";
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        inserted.Load(input, DataFormats.Xaml);

        await Assert.That(inserted.Text).IsEqualTo(trailing ? "A\r\nB\r\n" : "A\r\nB");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(trailing ? "XA\r\nB\r\nY\r\n" : "XA\r\nBY\r\n");
        await using var output = new MemoryStream();
        inserted.Save(output, DataFormats.Xaml);
        XElement root = XElement.Parse(Encoding.UTF8.GetString(output.ToArray()));
        await Assert.That(root.Name.LocalName).IsEqualTo(nameof(Section));
        await Assert.That(root.Attribute(nameof(Section.HasTrailingParagraphBreakOnPaste))?.Value).IsEqualTo(trailing ? null : "false");
    }

    /// <summary>Keeps a regular document section's marker from changing selected text or serialized roots.</summary>
    /// <param name="trailing">The nested section's marker.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedSectionMarkerDoesNotChangeFullDocumentSerialization(bool trailing)
    {
        Section section = new(new Paragraph(new Run("content"))) { HasTrailingParagraphBreakOnPaste = trailing };
        FlowDocument document = new(section);
        TextRange selection = new(document.ContentStart, document.ContentEnd);
        await Assert.That(selection.Text).IsEqualTo(ContentParagraph);
        await using var output = new MemoryStream();
        selection.Save(output, DataFormats.Xaml);
        XElement root = XElement.Parse(Encoding.UTF8.GetString(output.ToArray()));
        await Assert.That(root.Attribute(nameof(Section.HasTrailingParagraphBreakOnPaste))).IsNull();
        foreach (XElement descendant in root.Descendants())
        {
            await Assert.That(descendant.Attribute(nameof(Section.HasTrailingParagraphBreakOnPaste))).IsNull();
        }

        output.Position = 0;
        var destination = new FlowDocument(new Paragraph(new Run("XY")));
        TextPointer caret = DocumentTextPositions.AtTextOffset(destination, 1);
        TextRange inserted = new(caret, caret);
        inserted.Load(output, DataFormats.Xaml);
        await Assert.That(inserted.Text).IsEqualTo(ContentParagraph);
        await Assert.That(new TextRange(destination.ContentStart, destination.ContentEnd).Text).IsEqualTo("Xcontent\r\nY\r\n");
    }

    /// <summary>Keeps nested raw attributes from overriding the root fragment marker.</summary>
    /// <param name="rootTrailing">The root marker.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedRawMarkerDoesNotOverrideRootPasteBoundary(bool rootTrailing)
    {
        string payload = $"""
            <Section {NamespaceDeclaration} HasTrailingParagraphBreakOnPaste='{rootTrailing}'><Section HasTrailingParagraphBreakOnPaste='{!rootTrailing}'>
            <Paragraph>content</Paragraph></Section></Section>
            """;
        var document = new FlowDocument(new Paragraph(new Run("XY")));
        TextPointer caret = DocumentTextPositions.AtTextOffset(document, 1);
        TextRange inserted = new(caret, caret);
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        inserted.Load(input, DataFormats.Xaml);
        await Assert.That(inserted.Text).IsEqualTo(rootTrailing ? ContentParagraph : "content");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(rootTrailing ? "Xcontent\r\nY\r\n" : "XcontentY\r\n");
    }

    /// <summary>Preserves the same selected boundary through the HTML codec's internal XAML bridge.</summary>
    /// <param name="trailing">Whether HTML ends with a paragraph.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HtmlBridgeRetainsFinalParagraphBoundary(bool trailing)
    {
        string html = trailing ? "<p>A</p><p>B</p>" : "<p>A</p><b>B</b>";
        var source = new FlowDocument();
        TextRange selected = new(source.ContentStart, source.ContentEnd);
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(html));
        selected.Load(input, DataFormats.Html);
        await Assert.That(selected.Text).IsEqualTo(trailing ? "A\r\nB\r\n" : "A\r\nB");
        await using var output = new MemoryStream();
        selected.Save(output, DataFormats.Html);
        output.Position = 0;
        var destination = new FlowDocument(new Paragraph(new Run("XY")));
        TextPointer caret = DocumentTextPositions.AtTextOffset(destination, 1);
        TextRange inserted = new(caret, caret);
        inserted.Load(output, DataFormats.Html);
        await Assert.That(inserted.Text).IsEqualTo(selected.Text);
        await Assert.That(new TextRange(destination.ContentStart, destination.ContentEnd).Text).IsEqualTo(trailing ? "XA\r\nB\r\nY\r\n" : "XA\r\nBY\r\n");
    }
}
