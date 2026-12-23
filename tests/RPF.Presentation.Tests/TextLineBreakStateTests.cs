// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks formatter-produced continuation state against WPF 11.</summary>
[NotInParallel]
public sealed class TextLineBreakStateTests
{
    /// <summary>Width that wraps the sample text.</summary>
    private const double NarrowWidth = 25;

    /// <summary>Measurement service to restore after each case.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provide fallback advances when the requested family is unavailable.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FlowLayoutTestSupport.CharacterMeasurer();
    }

    /// <summary>Restore the process-wide service before other fixtures run.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Lines without open modifiers do not carry continuation records.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="width">The formatting width.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("AAA BBB CCC", NarrowWidth)]
    [Arguments("AAA BBB CCC", 1000D)]
    [Arguments("AAA\nBBB", NarrowWidth)]
    [Arguments("AAA\nBBB", 1000D)]
    [Arguments("", NarrowWidth)]
    [Arguments("", 1000D)]
    [Arguments("אבג דהו זחט", NarrowWidth)]
    [Arguments("אבג דהו זחט", 1000D)]
    public async Task NoOpenModifierHasNoBreak(string text, double width)
    {
        using var formatter = TextFormatter.Create();
        using var line = formatter.FormatLine(new PlainSource(text), 0, width, new ParagraphProperties(), null);
        await Assert.That(line.GetTextLineBreak()).IsNull();
    }

    /// <summary>Clones survive source line disposal and repeated reuse.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ModifierBreakCanBeClonedAndReused()
    {
        using var formatter = TextFormatter.Create();
        var source = new ModifierSource();
        var first = formatter.FormatLine(source, 0, NarrowWidth, new ParagraphProperties(), null);
        var position = first.Length;
        using var carried = first.GetTextLineBreak();
        await Assert.That(carried).IsNotNull();
        using var clone = carried!.Clone();
        await Assert.That(ReferenceEquals(carried, clone)).IsFalse();
        first.Dispose();
        using var next = formatter.FormatLine(source, position, NarrowWidth, new ParagraphProperties(), clone);
        using var repeated = formatter.FormatLine(source, position, NarrowWidth, new ParagraphProperties(), clone);
        await Assert.That(repeated.Length).IsEqualTo(next.Length);
        await Assert.That(repeated.Width).IsEqualTo(next.Width);
        carried.Dispose();
        carried.Dispose();
        using var after = carried.Clone();
        await Assert.That(ReferenceEquals(carried, after)).IsFalse();
        using var resumed = formatter.FormatLine(source, position, NarrowWidth, new ParagraphProperties(), after);
        await Assert.That(resumed.Length).IsEqualTo(next.Length);
        await Assert.That(resumed.Width).IsEqualTo(next.Width);
    }

    /// <summary>Opens a modifier before the first character.</summary>
    private sealed class ModifierSource : TextSource
    {
        /// <summary>Content following the opening modifier.</summary>
        private const string Text = "AAA BBB CCC";

        public override TextRun GetTextRun(int textSourceCharacterIndex)
        {
            if (textSourceCharacterIndex == 0)
            {
                return new OpenModifier();
            }

            var offset = textSourceCharacterIndex - 1;
            return offset < Text.Length ? new TextCharacters(Text, offset, Text.Length - offset, new RunProperties()) : new TextEndOfParagraph(1);
        }

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(0, new(CultureInfo.InvariantCulture, new CharacterBufferRange(string.Empty, 0, 0)));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Preserves the original properties across a line break.</summary>
    private sealed class OpenModifier : TextModifier
    {
        public override int Length => 1;

        public override TextRunProperties Properties => null!;

        public override bool HasDirectionalEmbedding => false;

        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextRunProperties ModifyProperties(TextRunProperties properties) => properties;
    }

    /// <summary>Supplies plain text without modifiers.</summary>
    /// <param name="text">The input text.</param>
    private sealed class PlainSource(string text) : TextSource
    {
        public override TextRun GetTextRun(int textSourceCharacterIndex) =>
            textSourceCharacterIndex >= text.Length
                ? new TextEndOfParagraph(1)
                : new TextCharacters(text, textSourceCharacterIndex, text.Length - textSourceCharacterIndex, new RunProperties());

        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) =>
            new(
                textSourceCharacterIndexLimit,
                new(CultureInfo.InvariantCulture, new CharacterBufferRange(text, 0, Math.Min(textSourceCharacterIndexLimit, text.Length))));

        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies a fixed font size and culture.</summary>
    private sealed class RunProperties : TextRunProperties
    {
        /// <summary>Font size in device-independent pixels.</summary>
        private const double FontSize = 12;

        public override Typeface Typeface => new("RPF Missing Continuation Test Font");

        public override double FontRenderingEmSize => FontSize;

        public override double FontHintingEmSize => FontSize;

        public override TextDecorationCollection TextDecorations => null!;

        public override Brush ForegroundBrush => Brushes.Black;

        public override Brush BackgroundBrush => null!;

        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        public override TextEffectCollection TextEffects => null!;
    }

    /// <summary>Wraps left-aligned text.</summary>
    private sealed class ParagraphProperties : TextParagraphProperties
    {
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        public override TextAlignment TextAlignment => TextAlignment.Left;

        public override double LineHeight => 0;

        public override bool FirstLineInParagraph => true;

        public override TextRunProperties DefaultTextRunProperties => new RunProperties();

        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        public override TextMarkerProperties TextMarkerProperties => null!;

        public override double Indent => 0;
    }
}
