// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks that justified formatted text widens the inner spaces of wrapped lines and leaves the last line of a paragraph alone.</summary>
[NotInParallel]
public sealed class FormattedTextJustifyTests
{
    /// <summary>The font size, which is also the advance of every character.</summary>
    private const double Advance = 10;

    /// <summary>The paragraph width: seven characters.</summary>
    private const double ParagraphWidth = 70;

    /// <summary>The text of two lines: "aa bb " and "cc dd".</summary>
    private const string Sentence = "aa bb cc dd";

    /// <summary>The index of the first letter of the second word.</summary>
    private const int SecondWord = 3;

    /// <summary>The index of the first letter of the second line.</summary>
    private const int SecondLine = 6;

    /// <summary>The index of the last letter.</summary>
    private const int LastLetter = 9;

    /// <summary>The characters in front of the second word of the first line.</summary>
    private const int CharactersBeforeSecondWord = 3;

    /// <summary>The characters in front of the last letter in its line.</summary>
    private const int CharactersBeforeLastLetter = 3;

    /// <summary>The width of the first line without its trailing space: five characters.</summary>
    private const double FirstLineWidth = 50;

    /// <summary>The width a justified first line adds to its only inner space.</summary>
    private const double ExtraWidth = ParagraphWidth - FirstLineWidth;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs fixed advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedAdvanceTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The extra width of a wrapped line goes to its inner space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InnerSpaceOfAWrappedLineTakesTheExtraWidth()
    {
        var formatted = Create(TextAlignment.Justify);
        await Assert.That(Left(formatted, SecondWord)).IsEqualTo((CharactersBeforeSecondWord * Advance) + ExtraWidth);
    }

    /// <summary>The last line of a paragraph is not justified.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastLineOfTheParagraphKeepsItsNaturalSpacing()
    {
        var formatted = Create(TextAlignment.Justify);

        await Assert.That(Left(formatted, SecondLine)).IsEqualTo(0.0);
        await Assert.That(Left(formatted, LastLetter)).IsEqualTo(CharactersBeforeLastLetter * Advance);
    }

    /// <summary>Left aligned text has natural spacing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftAlignedTextIsNotJustified()
    {
        var formatted = Create(TextAlignment.Left);

        await Assert.That(Left(formatted, SecondWord)).IsEqualTo(CharactersBeforeSecondWord * Advance);
    }

    /// <summary>A line without a width limit is not justified.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextWithoutWidthLimitIsNotJustified()
    {
        var formatted = Create(TextAlignment.Justify);
        formatted.MaxTextWidth = 0;

        await Assert.That(Left(formatted, SecondWord)).IsEqualTo(CharactersBeforeSecondWord * Advance);
    }

    /// <summary>Creates the wrapping text.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(TextAlignment alignment) =>
        new(Sentence, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Arial"), Advance, Brushes.Black)
        {
            MaxTextWidth = ParagraphWidth,
            TextAlignment = alignment,
        };

    /// <summary>Gets the left edge of one character's highlight.</summary>
    /// <param name="formatted">The formatted text.</param>
    /// <param name="index">The character index.</param>
    /// <returns>The left edge.</returns>
    private static double Left(FormattedText formatted, int index) => formatted.BuildHighlightGeometry(default, index, 1).Bounds.X;
}
