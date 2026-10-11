// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies flow ownership, formatting, and text edits.</summary>
public sealed class FlowDocumentTests
{
    /// <summary>Verifies equivalent independently owned decorations and brushes remain uniform.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FormattingQueriesCompareDecorationAndBrushValues()
    {
        var first = new Run("a")
        {
            TextDecorations = TextDecorations.Underline,
            Foreground = new SolidColorBrush(Colors.Black),
        };
        var second = new Run("b")
        {
            TextDecorations = TextDecorations.Underline,
            Foreground = new SolidColorBrush(Colors.Black),
        };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        var document = new FlowDocument(paragraph);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        var decorations = range.GetPropertyValue(Inline.TextDecorationsProperty);
        var brush = range.GetPropertyValue(TextElement.ForegroundProperty);
        second.TextDecorations = TextDecorations.Strikethrough;
        var mixed = range.GetPropertyValue(Inline.TextDecorationsProperty);
        await Assert.That(decorations).IsTypeOf<TextDecorationCollection>();
        await Assert.That(brush).IsTypeOf<SolidColorBrush>();
        await Assert.That(mixed).IsEqualTo(DependencyProperty.UnsetValue);
    }

    /// <summary>Verifies default and explicit normal weights have the same value.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DefaultFontWeightEqualsNormal()
    {
        var explicitNormal = FontWeight.FromOpenTypeWeight(FontWeights.Normal.ToOpenTypeWeight());
        await Assert.That(default(FontWeight)).IsEqualTo(FontWeights.Normal);
        await Assert.That(explicitNormal).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>Verifies nested text extraction and inherited formatting.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NestedContentInheritsFormattingAndProducesParagraphText()
    {
        var run = new Run("bold");
        var paragraph = new Paragraph(new Bold(run));
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add("line");
        var document = new FlowDocument(new Section(paragraph))
        {
            FontSize = "sample font size".Length
        };
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        var weight = run.FontWeight;
        var size = run.FontSize;
        var parent = run.Parent;
        await Assert.That(text).IsEqualTo("bold\r\nline\r\n");
        await Assert.That(weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(size).IsEqualTo((double)"sample font size".Length);
        await Assert.That(parent).IsTypeOf<Bold>();
    }

    /// <summary>Verifies selected runs split without losing inherited formatting.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task FormattingSplitsOnlySelectedText()
    {
        var bold = new Bold(new Run("abc"));
        var document = new FlowDocument(new Paragraph(bold));
        var start = DocumentTextPositions.AtTextOffset(document, 1);
        var end = DocumentTextPositions.AtTextOffset(document, "ab".Length);
        var range = new TextRange(start, end);
        range.ApplyPropertyValue(TextElement.FontStyleProperty, FontStyles.Italic);
        var runs = new Run[3];
        var runIndex = 0;
        foreach (var inline in bold.Inlines)
        {
            runs[runIndex] = (Run)inline;
            runIndex++;
        }

        var texts = $"{runs[0].Text},{runs[1].Text},{runs[2].Text}";
        var weights = Array.TrueForAll(runs, static run => run.FontWeight == FontWeights.Bold);
        var middleStyle = runs[1].FontStyle;
        var beforeStyle = runs[0].FontStyle;
        var selected = range.GetPropertyValue(TextElement.FontStyleProperty);
        var full = new TextRange(document.ContentStart, document.ContentEnd).GetPropertyValue(TextElement.FontStyleProperty);
        await Assert.That(texts).IsEqualTo("a,b,c");
        await Assert.That(weights).IsTrue();
        await Assert.That(middleStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(beforeStyle).IsEqualTo(FontStyles.Normal);
        await Assert.That(selected).IsEqualTo(FontStyles.Italic);
        await Assert.That(full).IsEqualTo(DependencyProperty.UnsetValue);
    }

    /// <summary>Verifies caret formatting survives insertion and selection collapse.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CaretFormattingAppliesToInsertedText()
    {
        var document = new FlowDocument(new Paragraph(new Run("abc")));
        var caret = DocumentTextPositions.AtTextOffset(document, 1);
        var selection = new TextSelection(caret, caret);
        selection.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
        selection.Text = "X";
        var inserted = selection.Text;
        var formatted = selection.GetPropertyValue(TextElement.FontWeightProperty);
        var all = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(inserted).IsEqualTo("X");
        await Assert.That(formatted).IsEqualTo(FontWeights.Bold);
        await Assert.That(all).IsEqualTo("aXbc\r\n");
    }

    /// <summary>Verifies multi-paragraph replacement and one revision per edit.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReplacementJoinsParagraphsAndRaisesOneChange()
    {
        var document = new FlowDocument(new Paragraph(new Run("abc")));
        document.Blocks.Add(new Paragraph(new Run("def")));
        var changed = 0;
        document.Changed += (_, _) => changed++;
        var revision = document.Revision;
        var range = new TextRange(DocumentTextPositions.AtTextOffset(document, 1), DocumentTextPositions.AtTextOffset(document, "abc\r\nd".Length));
        range.Text = "X\nY";
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        var difference = document.Revision - revision;
        await Assert.That(text).IsEqualTo("aX\r\nYef\r\n");
        await Assert.That(changed).IsEqualTo(1);
        await Assert.That(difference).IsEqualTo(1L);
    }

    /// <summary>Verifies ownership rejects duplicate attachment and cycles.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task CollectionRejectsSharedChildrenAndCycles()
    {
        var run = new Run("text");
        var paragraph = new Paragraph(run);
        await Assert.That(() => paragraph.Inlines.Add(run)).Throws<InvalidOperationException>();
        var span = new Span();
        await Assert.That(() => span.Inlines.Add(span)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies pointers cannot mix unrelated documents.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PointersRejectDifferentDocumentsAndBoundOffsets()
    {
        var first = new FlowDocument(new Paragraph(new Run("abc")));
        var second = new FlowDocument();
        var outside = first.ContentStart.GetPositionAtOffset(-1);
        var distance = new TextRange(first.ContentStart, first.ContentEnd).Text.Length;
        await Assert.That(outside).IsNull();
        await Assert.That(distance).IsEqualTo("abc\r\n".Length);
        await Assert.That(() => first.ContentStart.CompareTo(second.ContentStart)).Throws<ArgumentException>();
    }

    /// <summary>Verifies hyperlinks dispatch navigation without launching a process.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task HyperlinkDispatchesNavigationRequest()
    {
        var expectedUri = new Uri("https://example.com");
        var link = new Hyperlink(new Run("link"))
        {
            NavigateUri = expectedUri,
            TargetName = "frame"
        };
        Uri? uri = null;
        string? target = null;
        link.RequestNavigate += (_, args) =>
        {
            uri = args.Uri;
            target = args.Target;
        };
        link.DoClick();
        await Assert.That(uri).IsEqualTo(expectedUri);
        await Assert.That(target).IsEqualTo("frame");
    }
}
