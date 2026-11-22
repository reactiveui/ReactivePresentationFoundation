// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Fixed = RPF.Presentation.Tests.AnnotationFixedTestHost;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks annotations in a <see cref="DocumentViewer"/> that shows a fixed document: the locators with a page number and the points of the text,
/// the resolving of locators that WPF writes, the commands and <see cref="AnnotationHelper"/>, and the highlights and sticky notes on the page.
/// The first page has a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD"; the second page has "EA BB".
/// </summary>
[NotInParallel]
public sealed class AnnotationFixedDocumentTests
{
    /// <summary>The author of the annotations of the tests.</summary>
    private const string Author = "Ada";

    /// <summary>The number of values of a segment item.</summary>
    private const int ValuesOfASegment = 4;

    /// <summary>The number of text runs of the first page, which a segment from the last letter of the first line to the end of the page covers.</summary>
    private const int ThreeRuns = 3;

    /// <summary>The number of characters of "AB".</summary>
    private const int TwoLetters = 2;

    /// <summary>The number of letters of "CD".</summary>
    private const int TwoLettersOfTheSecondWord = 2;

    /// <summary>The distance from the left edge of the page to the left half of the first letter.</summary>
    private const double InsideFirstLetter = 11;

    /// <summary>The distance from the left edge of the page to the right half of the second letter.</summary>
    private const double InsideSecondLetter = 21;

    /// <summary>The distance from the left edge of the page to the left half of the second letter.</summary>
    private const double LeftOfSecondLetter = 17.5;

    /// <summary>The distance from the left edge of the page to the left half of the fourth letter, the first of "CD".</summary>
    private const double LeftOfFourthLetter = 26.5;

    /// <summary>The distance from the left edge of the page to the right half of the last letter of the first line.</summary>
    private const double InsideLastLetter = 36;

    /// <summary>The distance from the left edge of the page to the left half of the last letter of the first line.</summary>
    private const double InsideLastLetterLeft = 32;

    /// <summary>The colour of highlights without a colour of their own.</summary>
    private static readonly Color DefaultHighlight = Color.FromArgb(0x33, 0xFF, 0xFF, 0);

    /// <summary>The colour of the highlight that marks the anchor of a sticky note.</summary>
    private static readonly Color MarkedAnchor = Color.FromArgb(0x33, 0x80, 0xFF, 0x80);

    /// <summary>The colour of the highlight that marks the anchor of a sticky note that is active.</summary>
    private static readonly Color ActiveAnchor = Color.FromArgb(0x33, 0, 0xFF, 0);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics and an in-memory clipboard.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
        _ = InMemoryClipboardBackend.Install();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The service can be enabled on a viewer of a fixed document, and reports itself for the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheServiceCanBeEnabledOnAFixedDocumentViewer()
    {
        var (viewer, service, _) = Create(1);

        await Assert.That(service.IsEnabled).IsTrue();
        await Assert.That(AnnotationService.GetService(viewer)).IsSameReferenceAs(service);
    }

    /// <summary>A highlight of selected text has a locator with the page number and a part with the points of the start and end of the text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AHighlightHasAPageNumberAndTheTextPointsInItsLocator()
    {
        var (viewer, service, _) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);

        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        var locator = Host.FirstLocator(highlight);
        await Assert.That(locator.Parts.Count).IsEqualTo(TwoLetters);
        await Assert.That(locator.Parts[0].PartType).IsEqualTo(new("PageNumber", Host.BaseNamespace));
        await Assert.That(locator.Parts[0].NameValuePairs[Fixed.ValueItem]).IsEqualTo("0");
        await Assert.That(locator.Parts[1].PartType).IsEqualTo(new("FixedTextRange", Host.BaseNamespace));
        await Assert.That(locator.Parts[1].NameValuePairs["Count"]).IsEqualTo("1");
        var values = ReadPoints(locator.Parts[1].NameValuePairs[Fixed.SegmentItem]);
        await Assert.That(values.Length).IsEqualTo(ValuesOfASegment);
        await Assert.That(Math.Abs(values[0] - Fixed.Left)).IsLessThan(Fixed.Tolerance);
        await Assert.That(Math.Abs(values[2] - (Fixed.Left + (TwoLetters * Fixed.LetterWidth)))).IsLessThan(Fixed.Tolerance);
        await Assert.That(values[1]).IsGreaterThan(Fixed.FirstLine);
        await Assert.That(values[3]).IsEqualTo(values[1]);
        await Assert.That(ApplicationCommands.Copy.CanExecute(null, viewer)).IsFalse();
    }

    /// <summary>A locator that WPF writes for an XPS document, a page number and the points of a segment, resolves to the text between the points.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ALocatorOfWpfResolvesToTheTextBetweenItsPoints()
    {
        var (viewer, service, store) = Create(1);
        var annotation = Fixed.CreateAnnotation(0, Fixed.FirstWord);

        store.AddAnnotation(annotation);

        var drawn = Fixed.Highlighted(Root(viewer), DefaultHighlight);
        await Assert.That(drawn.Count).IsEqualTo(1);
        await Assert.That(Math.Abs(drawn[0].Rect.Width - (TwoLetters * Fixed.LetterWidth))).IsLessThan(Fixed.Tolerance);
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, annotation)).IsNotNull();
    }

    /// <summary>A segment whose end is on a later page starts at its point and runs to the end of the page, and an empty point stands for the edge of the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APointThatIsMissingStandsForTheEdgeOfThePage()
    {
        var (viewer, _, store) = Create(1);

        store.AddAnnotation(Fixed.CreateAnnotation(0, $"{InsideLastLetterLeft.ToString(CultureInfo.InvariantCulture)},14,,"));

        var drawn = Fixed.Highlighted(Root(viewer), DefaultHighlight);
        await Assert.That(drawn.Count).IsEqualTo(ThreeRuns);
    }

    /// <summary>A locator of a page that is not shown is not attached, and one that is shown is.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyTheLocatorsOfShownPagesAreAttached()
    {
        var (viewer, _, store) = Create(Fixed.TwoPages);

        store.AddAnnotation(Fixed.CreateAnnotation(1, Fixed.FirstWord));
        await Assert.That(Fixed.Highlighted(Root(viewer), DefaultHighlight).Count).IsEqualTo(0);

        store.AddAnnotation(Fixed.CreateAnnotation(0, Fixed.FirstWord));
        await Assert.That(Fixed.Highlighted(Root(viewer), DefaultHighlight).Count).IsEqualTo(1);
    }

    /// <summary>The annotation commands need a selection of the fixed text, as they do for a flow document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheCommandsNeedASelection()
    {
        var (viewer, _, _) = Create(1);
        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsFalse();
        await Assert.That(AnnotationService.DeleteAnnotationsCommand.CanExecute(null, viewer)).IsTrue();

        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);

        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsTrue();
        await Assert.That(AnnotationService.CreateTextStickyNoteCommand.CanExecute(null, viewer)).IsTrue();
        AnnotationService.CreateHighlightCommand.Execute(Brushes.Yellow, viewer);
        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsFalse();
        await Assert.That(Fixed.Highlighted(Root(viewer), Colors.Yellow).Count).IsEqualTo(1);
    }

    /// <summary>A highlight is drawn on its page behind the text with the colour of the annotation, and goes away with the annotation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AHighlightIsDrawnOnThePageAndRemovedWithTheAnnotation()
    {
        var (viewer, service, store) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);

        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        var drawn = Fixed.Highlighted(Root(viewer), Colors.Yellow);
        await Assert.That(drawn.Count).IsEqualTo(1);
        await Assert.That(Math.Abs(drawn[0].Rect.Width - (TwoLetters * Fixed.LetterWidth))).IsLessThan(Fixed.Tolerance);

        _ = store.DeleteAnnotation(highlight.Id);

        await Assert.That(Fixed.Highlighted(Root(viewer), Colors.Yellow).Count).IsEqualTo(0);
    }

    /// <summary>A highlight that is cleared in the middle keeps the two parts that remain.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClearingTheMiddleOfAHighlightLeavesTwoParts()
    {
        var (viewer, service, _) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideLastLetter);
        _ = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        Fixed.Drag(viewer, LeftOfSecondLetter, LeftOfFourthLetter);
        AnnotationHelper.ClearHighlightsForSelection(service);

        var drawn = Fixed.Highlighted(Root(viewer), Colors.Yellow);
        await Assert.That(drawn.Count).IsEqualTo(TwoLetters);
        await Assert.That(Math.Abs(drawn[0].Rect.Width - Fixed.LetterWidth)).IsLessThan(Fixed.Tolerance);
        await Assert.That(Math.Abs(drawn[1].Rect.Width - (TwoLettersOfTheSecondWord * Fixed.LetterWidth))).IsLessThan(Fixed.Tolerance);
    }

    /// <summary>A highlight that is cleared completely is deleted from the store.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClearingAHighlightCompletelyDeletesIt()
    {
        var (viewer, service, store) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        Fixed.Drag(viewer, InsideFirstLetter, InsideLastLetter);
        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(store.GetAnnotation(highlight.Id)).IsNull();
    }

    /// <summary>A text sticky note over fixed text is hosted over the page, and its anchor is marked.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AStickyNoteIsHostedOverThePage()
    {
        var (viewer, service, _) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);

        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, Author);

        var notes = Fixed.FindAll<StickyNoteControl>(Root(viewer));
        await Assert.That(notes.Count).IsEqualTo(1);
        await Assert.That(notes[0].Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(Fixed.Highlighted(Root(viewer), MarkedAnchor).Count + Fixed.Highlighted(Root(viewer), ActiveAnchor).Count).IsEqualTo(1);
    }

    /// <summary>The notes of the selection are deleted by the helper, and the highlight stays.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeletingTheNotesOfTheSelectionKeepsTheHighlights()
    {
        var (viewer, service, store) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);
        var note = AnnotationHelper.CreateTextStickyNoteForSelection(service, Author);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        Fixed.Drag(viewer, InsideFirstLetter, InsideLastLetter);
        AnnotationHelper.DeleteTextStickyNotesForSelection(service);

        await Assert.That(store.GetAnnotation(note.Id)).IsNull();
        await Assert.That(store.GetAnnotation(highlight.Id)).IsNotNull();
    }

    /// <summary>The anchor information of an annotation resolves its anchor in the fixed document.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TheAnchorInformationResolvesTheAnchor()
    {
        var (viewer, service, _) = Create(1);
        Fixed.Drag(viewer, InsideFirstLetter, InsideSecondLetter);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        var info = AnnotationHelper.GetAnchorInfo(service, highlight);

        await Assert.That(info).IsNotNull();
        await Assert.That(info!.ResolvedAnchor).IsNotNull();
        await Assert.That(info.Annotation).IsSameReferenceAs(highlight);
    }

    /// <summary>A selection over two pages is described by a group of two locators, each with the page number and the points of its page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ASelectionOverTwoPagesHasALocatorForEachPage()
    {
        var (viewer, service, _) = Create(Fixed.TwoPages);
        Fixed.SelectAll(viewer);

        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, Brushes.Yellow);

        var group = (ContentLocatorGroup)highlight.Anchors[0].ContentLocators[0];
        await Assert.That(group.Locators.Count).IsEqualTo(Fixed.TwoPages);
        await Assert.That(group.Locators[0].Parts[0].NameValuePairs[Fixed.ValueItem]).IsEqualTo("0");
        await Assert.That(group.Locators[1].Parts[0].NameValuePairs[Fixed.ValueItem]).IsEqualTo("1");
        await Assert.That(group.Locators[0].Parts[1].NameValuePairs[Fixed.SegmentItem]).EndsWith(",,");
        await Assert.That(group.Locators[1].Parts[1].NameValuePairs[Fixed.SegmentItem]).StartsWith(",,");
    }

    /// <summary>Gets the adorner layer of a viewer, which holds the highlights of the pages and the sticky notes, and not the text of the pages.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The adorner layer.</returns>
    private static AdornerLayer Root(DocumentViewer viewer) => AdornerLayer.GetAdornerLayer(viewer)!;

    /// <summary>Reads the four numbers of a segment item.</summary>
    /// <param name="segment">The item.</param>
    /// <returns>The numbers.</returns>
    private static double[] ReadPoints(string segment)
    {
        var parts = segment.Split(',');
        var values = new double[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            values[i] = double.Parse(parts[i], CultureInfo.InvariantCulture);
        }

        return values;
    }

    /// <summary>Hosts a viewer of the test document in an adorner decorator, lays it out and enables a service on it.</summary>
    /// <param name="pages">The number of pages of the document.</param>
    /// <returns>The viewer, the service and its store.</returns>
    private static (DocumentViewer Viewer, AnnotationService Service, XmlStreamStore Store) Create(int pages)
    {
        var viewer = new DocumentViewer { Document = Fixed.CreateDocument(pages) };
        _ = Fixed.HostViewer(viewer);
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        return (viewer, service, store);
    }
}
#endif
