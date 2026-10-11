// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Preserves structural CRLF parsing across raw UTF-16 text-effect boundaries.</summary>
[NotInParallel]
public sealed class RichTextBoxTextEffectNewlineTests
{
    /// <summary>The deterministic advance and text height.</summary>
    private const double FontSize = 12;

    /// <summary>The arranged viewport extent.</summary>
    private const double Extent = 120;

    /// <summary>The first run text symbol after its paragraph and run openings.</summary>
    private const int ContentStart = 2;

    /// <summary>The editor offset after the CRLF.</summary>
    private const int FollowingTextOffset = 3;

    /// <summary>The following run's editor offset.</summary>
    private const int FollowingRunOffset = 4;

    /// <summary>The preceding global backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new NewlineMeasurer();
    }

    /// <summary>Restores the preceding global backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Moving either invisible break edge preserves one line break and visible coverage.</summary>
    /// <param name="effectOffset">The effect's offset within the first run.</param>
    /// <param name="effectLength">The effect's UTF-16 length.</param>
    /// <param name="firstIsRed">Whether the first glyph is covered.</param>
    /// <param name="followingIsRed">Whether the glyph following the CRLF is covered.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, 2, false, true)]
    [Arguments(0, 2, true, false)]
    [Arguments(2, 1, false, false)]
    [Arguments(1, 1, false, false)]
    public async Task EffectEdgeInsideCrLfPreservesLayoutAndSymbolCoverage(int effectOffset, int effectLength, bool firstIsRed, bool followingIsRed)
    {
        var baseline = Create(new("A\r\nB"));
        var run = new Run("A\r\nB")
        {
            TextEffects = [new(null, Brushes.Red, null, ContentStart + effectOffset, effectLength)],
        };
        var editor = Create(run);
        var first = editor.GetCharacterRect(0);
        var following = editor.GetCharacterRect(FollowingTextOffset);
        var tail = editor.GetCharacterRect(FollowingRunOffset);
        await Assert.That(first).IsEqualTo(baseline.GetCharacterRect(0));
        await Assert.That(following).IsEqualTo(baseline.GetCharacterRect(FollowingTextOffset));
        await Assert.That(tail).IsEqualTo(baseline.GetCharacterRect(FollowingRunOffset));
        await Assert.That(following.Y).IsEqualTo(first.Bottom);
        await Assert.That(editor.HitTestPosition(new(following.X + 1, following.Y + 1))).IsEqualTo(FollowingTextOffset);
        await Assert.That(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart)).IsEqualTo(ContentStart);
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        List<FormattedTextDrawCommand> glyphs = [];
        var drawnText = new System.Text.StringBuilder();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand glyph)
            {
                glyphs.Add(glyph);
                _ = drawnText.Append(glyph.Text.Text);
            }
        }

        await Assert.That(drawnText.ToString()).IsEqualTo("ABC");
        await Assert.That(GlyphColor(glyphs, "A")).IsEqualTo(firstIsRed ? Colors.Red : Colors.Green);
        await Assert.That(GlyphColor(glyphs, "B")).IsEqualTo(followingIsRed ? Colors.Red : Colors.Green);
        await Assert.That(GlyphColor(glyphs, "C")).IsEqualTo(Colors.Green);
    }

    /// <summary>Arranges a document with a following run to expose source-position drift.</summary>
    /// <param name="run">The run containing the CRLF.</param>
    /// <returns>The arranged editor.</returns>
    private static RichTextBox Create(Run run)
    {
        var paragraph = new Paragraph(run);
        paragraph.Inlines.Add(new Run("C"));
        var editor = new RichTextBox(new(paragraph))
        {
            FontSize = FontSize,
            Foreground = Brushes.Green,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        editor.Measure(new(Extent, Extent));
        editor.Arrange(new(0, 0, Extent, Extent));
        return editor;
    }

    /// <summary>Reads a separately drawn visible character's retained solid foreground.</summary>
    /// <param name="glyphs">The retained text commands.</param>
    /// <param name="text">The visible character.</param>
    /// <returns>The captured foreground color.</returns>
    private static Color GlyphColor(IReadOnlyList<FormattedTextDrawCommand> glyphs, string text)
    {
        foreach (var glyph in glyphs)
        {
            if (glyph.Text.Text == text)
            {
                return ((SolidColorBrush)glyph.Text.Foreground).Color;
            }
        }

        throw new InvalidOperationException("The expected glyph was absent from the drawing.");
    }

    /// <summary>Measures each UTF-16 character with a fixed advance.</summary>
    private sealed class NewlineMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
