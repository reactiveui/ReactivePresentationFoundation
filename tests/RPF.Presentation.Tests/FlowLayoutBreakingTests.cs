// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Documents;
using System.Windows.Markup;
using RPF.Text;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies total-fit paragraph breaking and hyphenation in the flow layout.</summary>
[NotInParallel]
public sealed class FlowLayoutBreakingTests
{
    /// <summary>The number of characters of the lines of the paragraphs the tests break.</summary>
    private const int LineCharacters = 10;

    /// <summary>The width of a line of ten characters.</summary>
    private const double TenCharacters = LineCharacters * FontSize;

    /// <summary>The width of a line of seven and a half characters.</summary>
    private const double SevenAndAHalf = (7 * FontSize) + (FontSize / 2);

    /// <summary>The language the tests hyphenate.</summary>
    private const string Language = "en-AU";

    /// <summary>The paragraph the optimal tests break.</summary>
    private const string LooseParagraph = "aa bb cc dd eeee fffff";

    /// <summary>The word the hyphenation tests break.</summary>
    private const string Word = "hyphenation";

    /// <summary>The index of the letter c in the paragraph the optimal tests break.</summary>
    private const int LetterC = 6;

    /// <summary>The index of the letter n that ends the first line of the hyphenated word.</summary>
    private const int LetterN = 5;

    /// <summary>The index of the letter a that follows the hyphen of hyphenation.</summary>
    private const int LetterA = 6;

    /// <summary>The culture the tests hyphenate.</summary>
    private static readonly CultureInfo HyphenationCulture = CultureInfo.GetCultureInfo(Language);

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Gets the patterns of the example in the paper of Liang that describes the algorithm, for the word hyphenation.</summary>
    private static ReadOnlySpan<byte> LiangPatterns => "hy3ph he2n hena4 hen5at 1na n2at 1tio 2io o2n\n"u8;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Total-fit breaking moves the last words of the first line to the second when that avoids a very loose line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptimalBreakingAvoidsALooseLine()
    {
        var document = Narrow(LooseParagraph, TenCharacters);
        document.IsOptimalParagraphEnabled = true;
        var editor = Create(document);

        await Assert.That(editor.GetCharacterRect(LetterC).Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>Without the property the paragraph breaks greedily, so the same text puts a word on the first line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GreedyBreakingFillsTheFirstLine()
    {
        var editor = Create(Narrow(LooseParagraph, TenCharacters));

        await Assert.That(editor.GetCharacterRect(LetterC).Y).IsEqualTo(Inset);
    }

    /// <summary>With hyphenation enabled a word that does not fit breaks at a hyphenation opportunity and the line ends with a hyphen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyphenationBreaksAWordAndDrawsTheHyphen()
    {
        RegisterPatterns();
        try
        {
            var document = Narrow(Word, SevenAndAHalf);
            document.IsHyphenationEnabled = true;
            document.Language = XmlLanguage.GetLanguage(Language);
            var editor = Create(document);

            await Assert.That(editor.GetCharacterRect(LetterN).Y).IsEqualTo(Inset);
            await Assert.That(editor.GetCharacterRect(LetterA).Y).IsEqualTo(Inset + LineHeight);
            await Assert.That(DrawnTexts(editor).Exists(static text => text.Text == "-")).IsTrue();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Without hyphenation the same word is split at the width of the line and no hyphen is drawn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordsAreNotHyphenatedUnlessEnabled()
    {
        RegisterPatterns();
        try
        {
            var document = Narrow(Word, SevenAndAHalf);
            document.Language = XmlLanguage.GetLanguage(Language);
            var editor = Create(document);

            await Assert.That(editor.GetCharacterRect(LetterA).Y).IsEqualTo(Inset);
            await Assert.That(DrawnTexts(editor).Exists(static text => text.Text == "-")).IsFalse();
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Registers the pattern file of the example for the language of the tests.</summary>
    private static void RegisterPatterns()
    {
        using var stream = new MemoryStream(LiangPatterns.ToArray());
        HyphenationPatterns.Register(HyphenationCulture, stream);
    }

    /// <summary>Creates a document with one paragraph whose lines are as wide as a given width.</summary>
    /// <param name="text">The text of the paragraph.</param>
    /// <param name="lineWidth">The width of a line.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Narrow(string text, double lineWidth) =>
        Document(new Paragraph(new Run(text)) { Margin = new(0, 0, ContentWidth - lineWidth, 0) });
}
