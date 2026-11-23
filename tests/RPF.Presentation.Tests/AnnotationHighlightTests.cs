// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks that highlight annotations are drawn behind the text of the flow document viewers, and follow the annotations and the layout.</summary>
[NotInParallel]
public sealed class AnnotationHighlightTests
{
    /// <summary>The number of paragraphs of the long document, which is more than a page of the hosted viewer holds.</summary>
    private const int LongParagraphCount = 120;

    /// <summary>A column width that is wider than a page, which keeps the document in one column.</summary>
    private const double SingleColumnWidth = 5000;

    /// <summary>The colour of the first highlight that the tests create.</summary>
    private static readonly Color FirstColor = Color.FromRgb(0x20, 0xA0, 0x40);

    /// <summary>The colour of the second highlight that the tests create.</summary>
    private static readonly Color SecondColor = Color.FromRgb(0x30, 0x40, 0xC0);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A highlight of a scroll viewer is drawn behind each character of its text, and not behind other text.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightIsDrawnBehindItsTextInAScrollViewer()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, Host.AlphaSpace.Length, Host.Beta.Length);

        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(FirstColor));

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Beta.Length);
    }

    /// <summary>A highlight of a page viewer is drawn on the page that shows its text.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightIsDrawnBehindItsTextInAPageViewer()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection, 1, 0, Host.Delta.Length);

        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(FirstColor));
        Host.Layout(viewer);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Delta.Length);
    }

    /// <summary>A highlight that is loaded with the service, with the default colour of WPF when the annotation has none, is drawn.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightOfTheStoreIsDrawnInTheDefaultColor()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        service.Enable(store);
        Host.RunBackground(viewer);

        await Assert.That(Highlighted(viewer, Color.FromArgb(0x33, 0xFF, 0xFF, 0)).Count).IsEqualTo(Host.Alpha.Length);
    }

    /// <summary>Deleting the annotation, or disabling the service, removes the highlight.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ADeletedOrDisabledHighlightIsNotDrawn()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        var first = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(FirstColor));
        _ = Host.SelectText(viewer.Selection!, 1, 0, Host.Delta.Length);
        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(SecondColor));
        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Alpha.Length);

        _ = store.DeleteAnnotation(first.Id);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(0);
        await Assert.That(Highlighted(viewer, SecondColor).Count).IsEqualTo(Host.Delta.Length);
        service.Disable();
        await Assert.That(Highlighted(viewer, SecondColor).Count).IsEqualTo(0);
    }

    /// <summary>Another layout of the viewer draws the highlight again.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightSurvivesALayoutOfTheViewer()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.AlphaBeta.Length);
        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, new SolidColorBrush(FirstColor));

        viewer.InvalidateMeasure();
        Host.Layout(viewer);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.AlphaBeta.Length);
    }

    /// <summary>Where two highlights overlap, the one that was added first is drawn: each character is drawn once.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OverlappingHighlightsAreDrawnOnceWithTheFirstOnTop()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var first = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.AlphaBeta.Length));
        AddColor(first, FirstColor);
        var second = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(Host.AlphaSpace.Length, Host.FirstText.Length));
        AddColor(second, SecondColor);

        store.AddAnnotation(first);
        store.AddAnnotation(second);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.AlphaBeta.Length);
        await Assert.That(Highlighted(viewer, SecondColor).Count).IsEqualTo(Host.FirstText.Length - Host.AlphaBeta.Length);
    }

    /// <summary>A change of the colours in the cargo of the annotation is drawn.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AChangedColorIsDrawn()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        AddColor(highlight, FirstColor);
        store.AddAnnotation(highlight);

        highlight.Cargos.Clear();
        AddColor(highlight, SecondColor);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(0);
        await Assert.That(Highlighted(viewer, SecondColor).Count).IsEqualTo(Host.Alpha.Length);
    }

    /// <summary>A change of the anchor of the annotation moves the highlight.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AChangedAnchorMovesTheHighlight()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        AddColor(highlight, FirstColor);
        store.AddAnnotation(highlight);

        highlight.Anchors[0].ContentLocators.Clear();
        highlight.Anchors[0].ContentLocators.Add(Host.CreateLocator(Host.FlowDocumentId, Host.Segment(Host.BetaGamma.Length, Host.FirstText.Length)));

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Gamma.Length + 1);
    }

    /// <summary>A page viewer draws a highlight only on the page of its text, and draws it again when the page is shown again.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightIsDrawnOnTheOtherPageOfAPageViewer()
    {
        var document = new FlowDocument { FontSize = Host.LineHeight, ColumnWidth = SingleColumnWidth };
        Run last = new(Host.Delta);
        for (var index = 0; index < LongParagraphCount; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(Host.FirstText)) { Margin = new(0) });
        }

        document.Blocks.Add(new Paragraph(last) { Margin = new(0) });
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = document });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var start = Host.OffsetOf(last.ContentStart);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, $"{start},{start + Host.Delta.Length}");
        AddColor(highlight, FirstColor);
        store.AddAnnotation(highlight);
        Host.Layout(viewer);
        await Assert.That(viewer.PageCount).IsGreaterThan(1);
        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(0);

        viewer.LastPage();
        Host.Layout(viewer);
        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Delta.Length);

        viewer.FirstPage();
        Host.Layout(viewer);
        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(0);
        viewer.LastPage();
        Host.Layout(viewer);
        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Delta.Length);
    }

    /// <summary>A reader draws the highlights of the viewer that it shows, in scroll mode and in page mode.</summary>
    /// <param name="mode">The viewing mode of the reader.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(FlowDocumentReaderViewingMode.Scroll)]
    [Arguments(FlowDocumentReaderViewingMode.Page)]
    public async Task AReaderDrawsTheHighlightsOfItsViewer(FlowDocumentReaderViewingMode mode)
    {
        var viewer = Host.Host(new FlowDocumentReader { Document = Host.CreateDocument(), ViewingMode = mode });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        AddColor(highlight, FirstColor);

        store.AddAnnotation(highlight);
        Host.Layout(viewer);

        await Assert.That(Highlighted(viewer, FirstColor).Count).IsEqualTo(Host.Alpha.Length);
    }

    /// <summary>Gives a highlight annotation the colour in its cargo, as the helper does.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="color">The colour.</param>
    private static void AddColor(Annotation annotation, Color color)
    {
        AnnotationResource cargo = new("Highlight");
        var document = new System.Xml.XmlDocument();
        var colors = document.CreateElement("anb", nameof(Colors), Host.BaseNamespace);
        colors.SetAttribute("Background", color.ToString(System.Globalization.CultureInfo.InvariantCulture));
        cargo.Contents.Add(colors);
        annotation.Cargos.Add(cargo);
    }

    /// <summary>Records the drawing of a viewer and collects the rectangles that are filled with a colour.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="color">The colour.</param>
    /// <returns>The rectangles.</returns>
    private static List<RectangleDrawCommand> Highlighted(FrameworkElement viewer, Color color)
    {
        List<RectangleDrawCommand> matches = [];
        foreach (var command in Host.Draw(viewer))
        {
            if (command is RectangleDrawCommand { Brush: SolidColorBrush brush } rectangle && brush.Color == color)
            {
                matches.Add(rectangle);
            }
        }

        return matches;
    }
}
#endif
