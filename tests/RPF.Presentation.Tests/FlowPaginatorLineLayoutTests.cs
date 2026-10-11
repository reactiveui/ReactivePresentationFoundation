// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Documents;
using System.Windows.Markup;
using RPF.Text;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the paginator breaks lines the way the editor does: hyphenation and total-fit paragraphs apply to pages too.</summary>
[NotInParallel]
public sealed class FlowPaginatorLineLayoutTests
{
    /// <summary>The width of a page that holds seven and a half characters of a line.</summary>
    private const double SevenAndAHalf = 75;

    /// <summary>The width of a page that holds ten characters of a line.</summary>
    private const double TenCharacters = 100;

    /// <summary>The language the tests hyphenate.</summary>
    private const string Language = "en-AU";

    /// <summary>The word the hyphenation tests break.</summary>
    private const string Word = "hyphenation";

    /// <summary>The paragraph the optimal tests break.</summary>
    private const string LooseParagraph = "aa bb cc dd eeee fffff";

    /// <summary>The index of the letter n that ends the first line of the hyphenated word.</summary>
    private const int LetterN = 5;

    /// <summary>The index of the letter a that follows the hyphen of hyphenation.</summary>
    private const int LetterA = 6;

    /// <summary>The index of the letter c in the paragraph the optimal tests break.</summary>
    private const int LetterC = 6;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 400;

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

    /// <summary>With hyphenation enabled a word that does not fit the column breaks at a hyphenation opportunity on a page, as in the editor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyphenationBreaksAWordOnAPage()
    {
        RegisterPatterns();
        try
        {
            var document = Document(TextParagraph(Word));
            document.IsHyphenationEnabled = true;
            document.Language = XmlLanguage.GetLanguage(Language);
            var paginator = Paginate(document, SevenAndAHalf, PageHeight);
            using var page = paginator.GetPage(0);
            var host = HostOf(ColumnsOf(page)[0]);

            await Assert.That(host.GetCharacterRect(LetterN).Y).IsEqualTo(0);
            await Assert.That(host.GetCharacterRect(LetterA).Y).IsEqualTo(LineHeight);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Without hyphenation the word fills the line up to the column width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordsAreNotHyphenatedOnAPageUnlessEnabled()
    {
        RegisterPatterns();
        try
        {
            var document = Document(TextParagraph(Word));
            document.Language = XmlLanguage.GetLanguage(Language);
            var paginator = Paginate(document, SevenAndAHalf, PageHeight);
            using var page = paginator.GetPage(0);
            var host = HostOf(ColumnsOf(page)[0]);

            await Assert.That(host.GetCharacterRect(LetterA).Y).IsEqualTo(0);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>The hyphenation of a single block applies on a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockHyphenationAppliesOnAPage()
    {
        RegisterPatterns();
        try
        {
            var paragraph = TextParagraph(Word);
            paragraph.IsHyphenationEnabled = true;
            var document = Document(paragraph);
            document.Language = XmlLanguage.GetLanguage(Language);
            var paginator = Paginate(document, SevenAndAHalf, PageHeight);
            using var page = paginator.GetPage(0);
            var host = HostOf(ColumnsOf(page)[0]);

            await Assert.That(host.GetCharacterRect(LetterA).Y).IsEqualTo(LineHeight);
        }
        finally
        {
            _ = HyphenationPatterns.Unregister(HyphenationCulture);
        }
    }

    /// <summary>Total-fit breaking moves the last words of the first line to the second on a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptimalBreakingAvoidsALooseLineOnAPage()
    {
        var document = Document(TextParagraph(LooseParagraph));
        document.IsOptimalParagraphEnabled = true;
        var paginator = Paginate(document, TenCharacters, PageHeight);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(host.GetCharacterRect(LetterC).Y).IsEqualTo(LineHeight);
    }

    /// <summary>Without the property the same paragraph breaks greedily on a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GreedyBreakingFillsTheFirstLineOnAPage()
    {
        var document = Document(TextParagraph(LooseParagraph));
        var paginator = Paginate(document, TenCharacters, PageHeight);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);

        await Assert.That(host.GetCharacterRect(LetterC).Y).IsEqualTo(0);
    }

    /// <summary>Registers the pattern file of the example for the language of the tests.</summary>
    private static void RegisterPatterns()
    {
        using var stream = new MemoryStream(LiangPatterns.ToArray());
        HyphenationPatterns.Register(HyphenationCulture, stream);
    }
}
