// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks marker text, validation, and run boundaries.</summary>
public sealed partial class TextSimpleMarkerPropertiesTests
{
    /// <summary>Numbered styles emit the canonical invariant text at their boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumberedStylesProduceCanonicalText()
    {
        (TextMarkerStyle Style, int Index, string Expected)[] cases =
        [
            (TextMarkerStyle.Decimal, 1, "1."),
            (TextMarkerStyle.Decimal, Ten, "10."),
            (TextMarkerStyle.Decimal, int.MaxValue, "2147483647."),
            (TextMarkerStyle.LowerLatin, AlphabetLength, "z."),
            (TextMarkerStyle.LowerLatin, FirstRepeatedLetter, "aa."),
            (TextMarkerStyle.LowerLatin, LastDoubleLetter, "zz."),
            (TextMarkerStyle.LowerLatin, FirstTripleLetter, "aaa."),
            (TextMarkerStyle.LowerLatin, int.MaxValue, "fxshrxw."),
            (TextMarkerStyle.UpperLatin, AlphabetLength, "Z."),
            (TextMarkerStyle.UpperLatin, FirstRepeatedLetter, "AA."),
            (TextMarkerStyle.UpperLatin, LastDoubleLetter, "ZZ."),
            (TextMarkerStyle.UpperLatin, FirstTripleLetter, "AAA."),
            (TextMarkerStyle.UpperLatin, int.MaxValue, "FXSHRXW."),
            (TextMarkerStyle.UpperRoman, Four, "IV."),
            (TextMarkerStyle.UpperRoman, Nine, "IX."),
            (TextMarkerStyle.UpperRoman, MixedRoman, "CMXLIV."),
            (TextMarkerStyle.UpperRoman, LastRoman, "MMMCMXCIX."),
            (TextMarkerStyle.LowerRoman, Four, "iv."),
            (TextMarkerStyle.LowerRoman, Nine, "ix."),
            (TextMarkerStyle.LowerRoman, MixedRoman, "cmxliv."),
            (TextMarkerStyle.LowerRoman, LastRoman, "mmmcmxcix."),
            (TextMarkerStyle.UpperRoman, FirstRomanFallback, "4000"),
            (TextMarkerStyle.LowerRoman, FirstRomanFallback, "4000"),
            (TextMarkerStyle.UpperRoman, int.MaxValue, "2147483647"),
            (TextMarkerStyle.LowerRoman, int.MaxValue, "2147483647"),
        ];

        foreach (var (style, index, expected) in cases)
        {
            TextSource source = Create(style, index, new()).TextSource;
            TextCharacters run = (TextCharacters)source.GetTextRun(0);
            await Assert.That(ReadCharacters(run)).IsEqualTo(expected);
        }
    }

    /// <summary>Symbol styles keep WPF's Wingdings codes and canonical typeface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletsRetainWingdingsCodes()
    {
        (TextMarkerStyle Style, string Character)[] cases =
        [
            (TextMarkerStyle.Disc, "\u009f"),
            (TextMarkerStyle.Circle, "\u00a1"),
            (TextMarkerStyle.Square, "q"),
            (TextMarkerStyle.Box, "\u00a7"),
        ];

        foreach (var (style, character) in cases)
        {
            TextSource source = Create(style, NegativeIndex, new()).TextSource;
            TextCharacters run = (TextCharacters)source.GetTextRun(0);
            await Assert.That(ReadCharacters(run)).IsEqualTo(character);
            await Assert.That(run.Properties.Typeface.FontFamily.Source).IsEqualTo("Wingdings");
        }
    }

    /// <summary>Source character indices choose a suffix or a one-character paragraph terminator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetTextRunSlicesAndTerminates()
    {
        TextSource source = Create(TextMarkerStyle.Decimal, Ten, new()).TextSource;
        TextCharacters first = (TextCharacters)source.GetTextRun(0);
        TextCharacters suffix = (TextCharacters)source.GetTextRun(1);
        TextEndOfParagraph terminal = (TextEndOfParagraph)source.GetTextRun(first.Length);
        TextEndOfParagraph farther = (TextEndOfParagraph)source.GetTextRun(int.MaxValue);
        await Assert.That(ReadCharacters(first)).IsEqualTo("10.");
        await Assert.That(ReadCharacters(suffix)).IsEqualTo("0.");
        await Assert.That(suffix.Length).IsEqualTo(first.Length - 1);
        await Assert.That(terminal.Length).IsEqualTo(1);
        await Assert.That(farther.Length).IsEqualTo(1);
    }

    /// <summary>Text-effect indexing remains unsupported on a genuine marker source.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task TextEffectIndexCallbackIsUnsupported()
    {
        TextSource source = Create(TextMarkerStyle.Decimal, 1, new()).TextSource;
        await Assert.That(() => source.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(0))
            .Throws<NotSupportedException>();
    }

    /// <summary>None retains arbitrary offsets and bypasses paragraph defaults and marker indices.</summary>
    /// <param name="offset">The offset to preserve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    public async Task NonePreservesOffsetWithoutReadingDefaults(double offset)
    {
        TextSimpleMarkerProperties marker = new(TextMarkerStyle.None, offset, NegativeIndex, new RejectingParagraph());
        await Assert.That(marker.TextSource).IsNull();
        await Assert.That(BitConverter.DoubleToInt64Bits(marker.Offset)).IsEqualTo(BitConverter.DoubleToInt64Bits(offset));
    }

    /// <summary>Paragraph null checking precedes both invalid style and index checking.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorValidationUsesCanonicalParameterNamesAndOrder()
    {
        Exception? missing = Capture(static () => new TextSimpleMarkerProperties((TextMarkerStyle)int.MaxValue, MarkerOffset, 0, null!));
        Exception? invalid = Capture(static () => Create((TextMarkerStyle)int.MaxValue, 0, new()));
        Exception? zero = Capture(static () => Create(TextMarkerStyle.Decimal, 0, new()));
        Exception? negative = Capture(static () => Create(TextMarkerStyle.Decimal, NegativeIndex, new()));
        await Assert.That(((ArgumentNullException)missing!).ParamName).IsEqualTo("textParagraphProperties");
        await Assert.That(((ArgumentException)invalid!).ParamName).IsEqualTo("style");
        await Assert.That(((ArgumentOutOfRangeException)zero!).ParamName).IsEqualTo("autoNumberingIndex");
        await Assert.That(((ArgumentOutOfRangeException)negative!).ParamName).IsEqualTo("autoNumberingIndex");
    }

    /// <summary>Captures construction failures while preserving their parameter names.</summary>
    /// <param name="construction">The construction operation.</param>
    /// <returns>The thrown exception, if any.</returns>
    private static Exception? Capture(Func<TextSimpleMarkerProperties> construction)
    {
        try
        {
            _ = construction();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Rejects unexpected access to default run properties for empty markers.</summary>
    private sealed class RejectingParagraph : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => throw new InvalidOperationException();

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }
}
