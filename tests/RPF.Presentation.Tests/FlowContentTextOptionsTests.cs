// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that flow content (the rich text box and the pages of a flow document) reads the metrics mode, the language and the number substitution of each run.</summary>
[NotInParallel]
public sealed class FlowContentTextOptionsTests
{
    /// <summary>The text of five letters the width tests measure.</summary>
    private const string FiveLetters = "ABCDE";

    /// <summary>The width of the five letters in ideal mode, at an advance of 0.44 of the font size.</summary>
    private const double IdealWidth = 22;

    /// <summary>The width of the five letters in display mode at one pixel per unit: four pixels each.</summary>
    private const double DisplayWidth = 20;

    /// <summary>The index of the last letter of the five letters.</summary>
    private const int LastLetter = 4;

    /// <summary>The Arabic language of Saudi Arabia.</summary>
    private const string ArabicLanguage = "ar-sa";

    /// <summary>The Persian language of Iran.</summary>
    private const string PersianLanguage = "fa-IR";

    /// <summary>The Persian digits one, two and three.</summary>
    private const string PersianDigits = "۱۲۳";

    /// <summary>The page width the paginator tests use.</summary>
    private const double PageWidth = 300;

    /// <summary>The page height the paginator tests use.</summary>
    private const double PageHeight = 400;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The measurer the test installed.</summary>
    private FractionalTextShaper _shaper = new();

    /// <summary>Installs a measurer with fractional advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FractionalTextMeasurer();
        _shaper = new();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Ideal mode keeps the fractional advances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdealModeKeepsTheFractionalAdvances()
    {
        var editor = Create(Document(TextParagraph(FiveLetters)));
        await Assert.That(editor.GetCharacterRect(LastLetter).Right).IsEqualTo(IdealWidth + Inset).Within(Tolerance);
    }

    /// <summary>The mode of the host rounds the advances of the runs to whole pixels, and a change of it lays the content out again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheModeOfTheHostChangesTheAdvances()
    {
        var editor = Create(Document(TextParagraph(FiveLetters)));
        TextOptions.SetTextFormattingMode(editor, TextFormattingMode.Display);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(editor.GetCharacterRect(LastLetter).Right).IsEqualTo(DisplayWidth + Inset).Within(Tolerance);
        TextOptions.SetTextFormattingMode(editor, TextFormattingMode.Ideal);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(editor.GetCharacterRect(LastLetter).Right).IsEqualTo(IdealWidth + Inset).Within(Tolerance);
    }

    /// <summary>The mode of the document rounds the advances, and the mode of a run wins over the one of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheModeOfTheDocumentAndOfARunChangesTheAdvances()
    {
        var document = Document(TextParagraph(FiveLetters));
        var editor = Create(document);
        TextOptions.SetTextFormattingMode(document, TextFormattingMode.Display);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(editor.GetCharacterRect(LastLetter).Right).IsEqualTo(DisplayWidth + Inset).Within(Tolerance);
        var run = (Run)((Paragraph)document.Blocks.FirstBlock).Inlines.FirstInline;
        TextOptions.SetTextFormattingMode(run, TextFormattingMode.Ideal);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(editor.GetCharacterRect(LastLetter).Right).IsEqualTo(IdealWidth + Inset).Within(Tolerance);
    }

    /// <summary>The pages of a flow document read the mode of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagesReadTheModeOfTheDocument()
    {
        var document = Document(TextParagraph(FiveLetters));
        TextOptions.SetTextFormattingMode(document, TextFormattingMode.Display);
        var paginator = Paginate(document, PageWidth, PageHeight);
        using var page = paginator.GetPage(0);
        var host = HostOf(ColumnsOf(page)[0]);
        await Assert.That(host.GetCharacterRect(LastLetter).Right).IsEqualTo(DisplayWidth).Within(Tolerance);
    }

    /// <summary>The language of a run reaches the shaper of its measured text and the shaping options of its drawn text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheLanguageOfARunReachesTheShaper()
    {
        TextServices.Measurer = _shaper;
        var arabic = new Run("abc") { Language = XmlLanguage.GetLanguage(ArabicLanguage) };
        var plain = new Run("def");
        var editor = Create(Document(new Paragraph { Margin = default, Inlines = { arabic, plain } }));
        await Assert.That(_shaper.LastLanguage is null || _shaper.LanguageRequests > 0).IsTrue();
        await Assert.That(_shaper.LanguageRequests).IsGreaterThan(0);
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        var languages = new List<string?>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                languages.Add(text.Shaping.Language);
            }
        }

        await Assert.That(languages).Contains(ArabicLanguage);
        await Assert.That(languages).Contains((string?)null);
    }

    /// <summary>The number substitution of a run replaces its digits when it is measured and drawn, and the text of the document keeps them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheNumberSubstitutionOfARunReplacesItsDigits()
    {
        var run = new Run("123") { Language = XmlLanguage.GetLanguage(PersianLanguage) };
        NumberSubstitution.SetSubstitution(run, NumberSubstitutionMethod.Traditional);
        var document = Document(new Paragraph { Margin = default, Inlines = { run } });
        var editor = Create(document);
        var texts = DrawnTexts(editor);
        await Assert.That(texts[0].Text).IsEqualTo(PersianDigits);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text.TrimEnd()).IsEqualTo("123");
    }

    /// <summary>A change of the number substitution on the document or on the host lays the content out again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheSubstitutionOfTheDocumentOrHostLaysOutAgain()
    {
        var document = Document(new Paragraph { Margin = default, Inlines = { new Run("123") { Language = XmlLanguage.GetLanguage(PersianLanguage) } } });
        var editor = Create(document);
        await Assert.That(DrawnTexts(editor)[0].Text).IsEqualTo("123");
        NumberSubstitution.SetSubstitution(document, NumberSubstitutionMethod.Traditional);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(DrawnTexts(editor)[0].Text).IsEqualTo(PersianDigits);
        NumberSubstitution.SetSubstitution(document, NumberSubstitutionMethod.European);
        NumberSubstitution.SetSubstitution(editor, NumberSubstitutionMethod.Traditional);
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        await Assert.That(DrawnTexts(editor)[0].Text).IsEqualTo("123");
    }
}
