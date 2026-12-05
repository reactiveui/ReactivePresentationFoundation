// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises externally authored HTML and passive rich import.</summary>
public sealed class RichHtmlCodecTests
{
    /// <summary>The expected imported image width.</summary>
    private const double ImageWidth = 12D;

    /// <summary>The expected imported image height.</summary>
    private const double ImageHeight = 9D;

    /// <summary>The expected font size after converting points to pixels.</summary>
    private const double ExpectedFontSize = 24D;

    /// <summary>The selected text with meaningful double spaces and markup.</summary>
    private const string SelectedText = "A  <&>";

    /// <summary>The destination text surrounding an inserted fragment.</summary>
    private const string DestinationText = "AB";

    /// <summary>Verifies passive embedded PNG images retain visual dimensions.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadDataPngPreservesImageBytesAndDimensions()
    {
        const string encoded = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aX1sAAAAASUVORK5CYII=";
        var document = Load($"<p><img src='data:image/png;base64,{encoded}' width='12' height='9'></p>");
        var container = FindInline<InlineUIContainer>(document);
        var image = await Assert.That(container.Child).IsTypeOf<Image>();
        ArgumentNullException.ThrowIfNull(image);
        var bitmap = await Assert.That(image.Source).IsTypeOf<System.Windows.Media.Imaging.BitmapSource>();
        ArgumentNullException.ThrowIfNull(bitmap);
        await Assert.That(image.Width).IsEqualTo(ImageWidth);
        await Assert.That(image.Height).IsEqualTo(ImageHeight);
        await Assert.That(Convert.ToBase64String(bitmap.GetEncodedBytes())).IsEqualTo(encoded);
        await using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Html);
        var restored = Load(Encoding.UTF8.GetString(stream.ToArray()));
        var restoredContainer = FindInline<InlineUIContainer>(restored);
        var restoredImage = await Assert.That(restoredContainer.Child).IsTypeOf<Image>();
        ArgumentNullException.ThrowIfNull(restoredImage);
        var restoredBitmap = await Assert.That(restoredImage.Source).IsTypeOf<System.Windows.Media.Imaging.BitmapSource>();
        ArgumentNullException.ThrowIfNull(restoredBitmap);
        await Assert.That(restoredImage.Width).IsEqualTo(ImageWidth);
        await Assert.That(restoredImage.Height).IsEqualTo(ImageHeight);
        await Assert.That(Convert.ToBase64String(restoredBitmap.GetEncodedBytes())).IsEqualTo(encoded);
    }

    /// <summary>Verifies imported links retain passive navigation.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadExternalLinkPreservesNavigationAndFormatting()
    {
        var document = Load("<p><a href='https://example.org/path?x=1&amp;y=2' target='_blank'><b>link</b></a></p>");
        var link = FindInline<Hyperlink>(document);
        await Assert.That(link.NavigateUri?.OriginalString).IsEqualTo("https://example.org/path?x=1&y=2");
        await Assert.That(link.TargetName).IsEqualTo("_blank");
        var range = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, "link".Length));
        await Assert.That(range.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Verifies HTML parser recovery, Unicode and semantic paragraph breaks.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadHtmlOptionalEndTagsAndEntitiesPreservesParagraphs()
    {
        var document = Load("<p>caf&eacute; 😀<br>next<p>終");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("café 😀\r\nnext\r\n終\r\n");
    }

    /// <summary>Verifies inline HTML paste preserves the destination paragraph.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadInlineFragmentJoinsDestinationParagraph()
    {
        var document = new FlowDocument(new Paragraph(new Run(DestinationText)));
        var position = DocumentTextPositions.AtTextOffset(document, 1);
        await using var stream = new MemoryStream("<b>X</b>"u8.ToArray());
        new TextRange(position, position).Load(stream, DataFormats.Html);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("AXB\r\n");
    }

    /// <summary>Verifies inherited and overridden character formatting.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadNestedCssResolvesFormatting()
    {
        var document = Load("<div style='color:rgb(255,0,0);background-color:#ff0;font-family:Arial;font-size:18pt'>"
            + "<p style='text-align:center'><b>A<span style='color:#00f;font-style:italic'>B</span></b></p></div>");
        var range = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, 1));
        await Assert.That(range.GetPropertyValue(TextElement.FontSizeProperty)).IsEqualTo(ExpectedFontSize);
        var family = await Assert.That(range.GetPropertyValue(TextElement.FontFamilyProperty)).IsTypeOf<FontFamily>();
        ArgumentNullException.ThrowIfNull(family);
        await Assert.That(family.Source).IsEqualTo("Arial");
        var background = await Assert.That(range.GetPropertyValue(TextElement.BackgroundProperty)).IsTypeOf<SolidColorBrush>();
        ArgumentNullException.ThrowIfNull(background);
        await Assert.That(background.Color).IsEqualTo(Color.FromRgb(byte.MaxValue, byte.MaxValue, 0));
        await Assert.That(range.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(FontWeights.Bold);
        await Assert.That(((SolidColorBrush)range.GetPropertyValue(TextElement.ForegroundProperty)!).Color).IsEqualTo(Colors.Red);
        range.Select(DocumentTextPositions.AtTextOffset(document, 1), DocumentTextPositions.AtTextOffset(document, DestinationText.Length));
        await Assert.That(range.GetPropertyValue(TextElement.FontStyleProperty)).IsEqualTo(FontStyles.Italic);
        await Assert.That(((SolidColorBrush)range.GetPropertyValue(TextElement.ForegroundProperty)!).Color).IsEqualTo(Color.FromRgb(0, 0, byte.MaxValue));
    }

    /// <summary>Verifies whitespace collapse from external HTML.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadNormalWhitespaceCollapsesHtmlSpacing()
    {
        var document = Load("<p>A \n\t B&nbsp; C</p>");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("A B\u00a0 C\r\n");
    }

    /// <summary>Verifies an explicit paragraph closes before destination content.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadParagraphFragmentPreservesTrailingBoundary()
    {
        var document = new FlowDocument(new Paragraph(new Run(DestinationText)));
        var position = DocumentTextPositions.AtTextOffset(document, 1);
        await using var stream = new MemoryStream("<p>X</p>"u8.ToArray());
        new TextRange(position, position).Load(stream, DataFormats.Html);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("AX\r\nB\r\n");
    }

    /// <summary>Verifies unsupported rich content is rejected explicitly.</summary>
    /// <param name = "html">The unsupported fragment.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments("<script>alert(1)</script>")]
    [Arguments("<span onclick='alert(1)'>x</span>")]
    [Arguments("<a href='javascript:alert(1)'>x</a>")]
    [Arguments("<table border='1'><tr><td>x</td></tr></table>")]
    [Arguments("<span style='position:absolute'>x</span>")]
    [Arguments("<img src='https://example.org/a.png'>")]
    public async Task LoadUnsupportedContentRejects(string html)
    {
        await Assert.That(() => Load(html)).ThrowsException();
    }

    /// <summary>Verifies full HTML documents import body formatting and paragraph boundaries.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LoadWellFormedDocumentPreservesBodyFormatting()
    {
        var document = Load("<!DOCTYPE html><html><head><meta charset='utf-8'></head><body style='color:#f00'><p><u>One</u></p><p>Two</p></body></html>");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("One\r\nTwo\r\n");
        var range = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, "One".Length));
        await Assert.That(((SolidColorBrush)range.GetPropertyValue(TextElement.ForegroundProperty)!).Color).IsEqualTo(Colors.Red);
        var decorations = await Assert.That(range.GetPropertyValue(Inline.TextDecorationsProperty)).IsTypeOf<TextDecorationCollection>();
        ArgumentNullException.ThrowIfNull(decorations);
        await Assert.That(decorations.Count).IsEqualTo(1);
        await Assert.That(decorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
    }

    /// <summary>Verifies HTML output encodes markup and preserves selected whitespace.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task SaveSelectedInlineTextEncodesMarkupAndPreservesSpacing()
    {
        var document = new FlowDocument(new Paragraph(new Run(SelectedText)));
        var selection = new TextRange(document.ContentStart, DocumentTextPositions.AtTextOffset(document, SelectedText.Length));
        await using var stream = new MemoryStream();
        selection.Save(stream, DataFormats.Html);
        var html = Encoding.UTF8.GetString(stream.ToArray());
        await Assert.That(html).Contains("&lt;&amp;&gt;");
        await Assert.That(html).Contains("white-space:pre-wrap");
        stream.Position = 0;
        var restored = new FlowDocument();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, DataFormats.Html);
        await Assert.That(new TextRange(restored.ContentStart, DocumentTextPositions.AtTextOffset(restored, SelectedText.Length)).Text).IsEqualTo(SelectedText);
    }

    /// <summary>Finds a top-level inline of the required type.</summary>
    /// <typeparam name = "T">The expected inline type.</typeparam>
    /// <param name = "document">The document.</param>
    /// <returns>The matching inline.</returns>
    private static T FindInline<T>(FlowDocument document)
        where T : Inline
    {
        foreach (var block in document.Blocks)
        {
            if (block is not Paragraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is T match)
                {
                    return match;
                }
            }
        }

        throw new InvalidOperationException("The expected inline was not imported.");
    }

    /// <summary>Loads an HTML representation through the public text range API.</summary>
    /// <param name = "html">The fragment.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Load(string html)
    {
        var document = new FlowDocument();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(html));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Html);
        return document;
    }
}
