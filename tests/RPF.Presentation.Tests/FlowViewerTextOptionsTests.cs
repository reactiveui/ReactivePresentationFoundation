// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Markup;
using static RPF.Presentation.Tests.FlowDocumentPageViewerStyleTests;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the flow document viewers pass the metrics mode, the number substitution and the language that are set on them to the text of their document.</summary>
[NotInParallel]
public sealed class FlowViewerTextOptionsTests
{
    /// <summary>The text of five letters the width tests measure.</summary>
    private const string FiveLetters = "ABCDE";

    /// <summary>The width of the five letters in ideal mode, at an advance of 0.44 of the font size.</summary>
    private const double IdealWidth = 22;

    /// <summary>The width of the five letters in display mode at one pixel per unit: four pixels each.</summary>
    private const double DisplayWidth = 20;

    /// <summary>The index of the last letter of the five letters.</summary>
    private const int LastLetter = 4;

    /// <summary>The Persian language of Iran.</summary>
    private const string PersianLanguage = "fa-IR";

    /// <summary>The Persian digits one, two and three.</summary>
    private const string PersianDigits = "۱۲۳";

    /// <summary>The distance below which two widths are the same.</summary>
    private const double WidthTolerance = 0.01;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a measurer with fractional advances.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FractionalTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The scrolling viewer measures its text in the metrics mode that is set on the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheScrollViewerReadsTheModeOfTheViewer()
    {
        var viewer = Host(new FlowDocumentScrollViewer { Document = Document(TextParagraph(FiveLetters)) });
        var ideal = TextWidth(ScrollHost(viewer));
        TextOptions.SetTextFormattingMode(viewer, TextFormattingMode.Display);
        Layout(viewer);

        await Assert.That(ideal).IsEqualTo(IdealWidth).Within(WidthTolerance);
        await Assert.That(TextWidth(ScrollHost(viewer))).IsEqualTo(DisplayWidth).Within(WidthTolerance);
    }

    /// <summary>The scrolling viewer draws digits with the number substitution that is set on the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheScrollViewerReadsTheNumberSubstitutionOfTheViewer()
    {
        var viewer = Host(new FlowDocumentScrollViewer { Document = PersianDocument() });
        NumberSubstitution.SetSubstitution(viewer, NumberSubstitutionMethod.Traditional);
        Layout(viewer);

        await Assert.That(DrawnTexts(ScrollHost(viewer))[0].Text).IsEqualTo(PersianDigits);
    }

    /// <summary>The page viewer paginates its document in the metrics mode that is set on the viewer, and a change of the mode paginates again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePageViewerReadsTheModeOfTheViewer()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = Document(TextParagraph(FiveLetters)) });
        var ideal = PageTextWidth(viewer.Document!);
        TextOptions.SetTextFormattingMode(viewer, TextFormattingMode.Display);
        Layout(viewer);
        var display = PageTextWidth(viewer.Document!);
        TextOptions.SetTextFormattingMode(viewer, TextFormattingMode.Ideal);
        Layout(viewer);

        await Assert.That(ideal).IsEqualTo(IdealWidth).Within(WidthTolerance);
        await Assert.That(display).IsEqualTo(DisplayWidth).Within(WidthTolerance);
        await Assert.That(PageTextWidth(viewer.Document!)).IsEqualTo(IdealWidth).Within(WidthTolerance);
    }

    /// <summary>The page viewer draws digits with the number substitution that is set on the viewer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePageViewerReadsTheNumberSubstitutionOfTheViewer()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = PersianDocument() });
        NumberSubstitution.SetSubstitution(viewer, NumberSubstitutionMethod.Traditional);
        Layout(viewer);

        using var page = viewer.Document!.DocumentPaginator.GetPage(0);

        await Assert.That(ColumnDrawnText(HostOf(ColumnsOf(page)[0]))).IsEqualTo(PersianDigits);
    }

    /// <summary>The reader in page mode paginates its document in the metrics mode that is set on the reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheReaderReadsTheModeOfTheReader()
    {
        var reader = Host(new FlowDocumentReader { Document = Document(TextParagraph(FiveLetters)), ViewingMode = FlowDocumentReaderViewingMode.Page });
        TextOptions.SetTextFormattingMode(reader, TextFormattingMode.Display);
        Layout(reader);

        await Assert.That(PageTextWidth(reader.Document!)).IsEqualTo(DisplayWidth).Within(WidthTolerance);
    }

    /// <summary>The reader in scroll mode shows its document in the metrics mode and with the number substitution that are set on the reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheReaderInScrollModeReadsTheOptionsOfTheReader()
    {
        var reader = Host(new FlowDocumentReader { Document = PersianDocument(), ViewingMode = FlowDocumentReaderViewingMode.Scroll });
        TextOptions.SetTextFormattingMode(reader, TextFormattingMode.Display);
        NumberSubstitution.SetSubstitution(reader, NumberSubstitutionMethod.Traditional);
        Layout(reader);
        var scroll = Find<FlowDocumentScrollViewer>(reader);

        await Assert.That(scroll).IsNotNull();
        await Assert.That(DrawnTexts(ScrollHost(scroll!))[0].Text).IsEqualTo(PersianDigits);
    }

    /// <summary>The language that is set on the viewer reaches the shaper through the pages of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePageViewerPassesItsLanguageToThePages()
    {
        var shaper = new FractionalTextShaper();
        TextServices.Measurer = shaper;
        var viewer = Host(new FlowDocumentPageViewer { Document = Document(TextParagraph(FiveLetters)), Language = XmlLanguage.GetLanguage(PersianLanguage) });
        Layout(viewer);

        _ = PageTextWidth(viewer.Document!);

        await Assert.That(shaper.LanguageRequests).IsGreaterThan(0);
    }

    /// <summary>Creates a document with a Persian paragraph of three digits.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument PersianDocument() =>
        Document(new Paragraph { Margin = default, Inlines = { new Run("123") { Language = XmlLanguage.GetLanguage(PersianLanguage) } } });

    /// <summary>Gets the first text that the view of a column draws.</summary>
    /// <param name="host">The editor of a column.</param>
    /// <returns>The text with the digits that are drawn.</returns>
    private static string ColumnDrawnText(RichTextBox host)
    {
        _ = host.ApplyTemplate();
        var view = ((Decorator)host.Template!.FindName(RichTextBoxTestViews.ContentHostName, host)!).Child;
        using var drawing = new DrawingRecorder();
        view.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                return text.Text.Text;
            }
        }

        return string.Empty;
    }

    /// <summary>Gets the editor inside a scrolling viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The editor that shows the document.</returns>
    private static RichTextBox ScrollHost(FlowDocumentScrollViewer viewer) => Find<RichTextBox>(viewer)!;

    /// <summary>Gets the width of the five letters of the first paragraph that an editor shows.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The distance from the left edge of the first letter to the right edge of the last.</returns>
    private static double TextWidth(RichTextBox editor) => editor.GetCharacterRect(LastLetter).Right - editor.GetCharacterRect(0).Left;

    /// <summary>Gets the width of the five letters on the first page of a document.</summary>
    /// <param name="document">The document, whose paginator is asked for the page.</param>
    /// <returns>The distance from the left edge of the first letter to the right edge of the last.</returns>
    private static double PageTextWidth(IDocumentPaginatorSource document)
    {
        using var page = document.DocumentPaginator.GetPage(0);
        return TextWidth(HostOf(ColumnsOf(page)[0]));
    }
}
#endif
