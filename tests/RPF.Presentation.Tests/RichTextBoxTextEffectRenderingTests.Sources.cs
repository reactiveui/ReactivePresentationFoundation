// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks absolute container symbols independently of projected UTF-16 editor offsets.</summary>
public sealed partial class RichTextBoxTextEffectRenderingTests
{
    /// <summary>Uses only the immediate leaf's collection, without concatenating ancestor collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRunUsesOwnCollectionAndIgnoresSpanParagraphAndDocumentEffects()
    {
        var run = new Run("AB") { TextEffects = [Effect(NestedTextStart, 1, Brushes.Blue)] };
        var span = new Span(run) { TextEffects = [Effect(0, AllSymbols, Brushes.Red)] };
        var paragraph = new Paragraph(span) { TextEffects = [Effect(0, AllSymbols, Brushes.Red)] };
        var editor = Create(paragraph);
        editor.Document.TextEffects = [Effect(0, AllSymbols, Brushes.Red)];
        Layout(editor);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart)).IsEqualTo(NestedTextStart);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Ancestor effects do not create implicit leaf collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorCollectionsDoNotPartitionAnUnownedRun()
    {
        var run = new Run("AV");
        var span = new Span(run) { TextEffects = [Effect(NestedTextStart + 1, 1, Brushes.Red)] };
        var paragraph = new Paragraph(span) { TextEffects = [Effect(NestedTextStart + 1, 1, Brushes.Blue)] };
        var editor = Create(paragraph);
        editor.Document.TextEffects = [Effect(NestedTextStart + 1, 1, Brushes.Red)];
        Layout(editor);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AV");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(editor.GetCharacterRect(PairCount).X).IsEqualTo(Inset + PairWidth);
    }

    /// <summary>Counts both sibling run edges before the second run's first text character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiblingRunUsesAbsoluteContainerPositions()
    {
        const int SecondRunStart = 6;
        var paragraph = new Paragraph(new Run("AB"));
        var second = new Run("CD") { TextEffects = [Effect(SecondRunStart, 1, Brushes.Blue)] };
        paragraph.Inlines.Add(second);
        var editor = Create(paragraph);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(second.ContentStart)).IsEqualTo(SecondRunStart);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(ThreeFragments);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("AB");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("C");
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(glyphs[2].Text.Text).IsEqualTo("D");
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Green);
    }

    /// <summary>Counts empty element edges and embedded-object symbols in the effect source.</summary>
    /// <param name="prefixKind">The structural prefix kind.</param>
    /// <param name="textStart">The expected first text symbol.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 4)]
    [Arguments(1, 4)]
    [Arguments(2, 5)]
    [Arguments(3, 4)]
    public async Task StructuralPrefixAdvancesAbsoluteSourcePosition(int prefixKind, int textStart)
    {
        const int EmbeddedObjectKind = 2;
        Inline prefix = prefixKind switch
        {
            0 => new Run(),
            1 => new LineBreak(),
            EmbeddedObjectKind => new InlineUIContainer(new Border { Width = FontSize, Height = FontSize }),
            _ => new InlineUIContainer(),
        };
        var paragraph = new Paragraph(prefix);
        var run = new Run("AB") { TextEffects = [Effect(textStart, 1, Brushes.Blue)] };
        paragraph.Inlines.Add(run);
        var editor = Create(paragraph);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart)).IsEqualTo(textStart);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Green);
    }

    /// <summary>Paragraph separators affect projected offsets differently from structural source positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowingParagraphCountsElementEdgesRatherThanProjectedCrLf()
    {
        const int SecondParagraphTextStart = 7;
        const int SecondParagraphTextOffset = 3;
        var second = new Run("BC") { TextEffects = [Effect(SecondParagraphTextStart, 1, Brushes.Blue)] };
        var editor = Create(new(new Run("A")));
        editor.Document.Blocks.Add(new Paragraph(second));
        Layout(editor);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(second.ContentStart)).IsEqualTo(SecondParagraphTextStart);
        await Assert.That(new TextRange(editor.Document.ContentStart, second.ContentStart).Text).IsEqualTo("A\r\n");
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(ThreeFragments);
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("B");
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Green);
        var rectangle = editor.GetCharacterRect(SecondParagraphTextOffset);
        await Assert.That(editor.HitTestPosition(new(rectangle.X + 1, rectangle.Y + 1))).IsEqualTo(SecondParagraphTextOffset);
    }

    /// <summary>A supplementary character occupies two source symbols before the following letter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SupplementaryCharacterCountsBothUtf16Units()
    {
        const int FollowingLetterStart = 4;
        var run = new Run("\U0001F600A") { TextEffects = [Effect(FollowingLetterStart, 1, Brushes.Red)] };
        var editor = Create(new(run));
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart)).IsEqualTo(FirstTextStart);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(PairCount);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("\U0001F600");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Red);
    }

    /// <summary>Wrapping preserves the absolute effect source interval across line boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedRangeRetainsAbsoluteOffsetsAcrossBothLines()
    {
        const int FourFragments = 4;
        const int SecondLineOffset = 2;
        var editor = Create(new(new Run("ABCD") { TextEffects = [Effect(FirstTextStart + 1, PairCount, Brushes.Blue)] }), FontSize + Inset + Inset);
        var glyphs = Glyphs(Draw(editor));
        await Assert.That(glyphs.Length).IsEqualTo(FourFragments);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(glyphs[1].Text.Text).IsEqualTo("B");
        await Assert.That(glyphs[2].Text.Text).IsEqualTo("C");
        await Assert.That(glyphs[3].Text.Text).IsEqualTo("D");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Green);
        await Assert.That(ColorOf(glyphs[1])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[2])).IsEqualTo(Colors.Blue);
        await Assert.That(ColorOf(glyphs[3])).IsEqualTo(Colors.Green);
        await Assert.That(editor.GetCharacterRect(SecondLineOffset).X).IsEqualTo(Inset);
        await Assert.That(editor.GetCharacterRect(SecondLineOffset).Y).IsGreaterThan(editor.GetCharacterRect(0).Y);
    }
}
