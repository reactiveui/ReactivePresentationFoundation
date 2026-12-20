// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Fixed = RPF.Presentation.Tests.AnnotationFixedTestHost;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the annotation service attaches the annotations of the pages that a document viewer shows, and loads and unloads them as the pages change.</summary>
[NotInParallel]
public sealed class AnnotationVisiblePagesTests
{
    /// <summary>The number of paragraphs that make the flow document longer than a page.</summary>
    private const int ManyParagraphs = 150;

    /// <summary>A column width wider than the page, which gives the pages one column.</summary>
    private const double SingleColumnWidth = 5000;

    /// <summary>The colour of highlights without a colour of their own.</summary>
    private static readonly Color DefaultHighlight = Color.FromArgb(0x33, 0xFF, 0xFF, 0);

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

    /// <summary>The annotations of the store that are on a page that is not shown are not attached when the service loads.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyTheAnnotationsOfTheShownPageAreLoaded()
    {
        var store = Host.CreateStore();
        store.AddAnnotation(Fixed.CreateAnnotation(0, Fixed.FirstWord));
        store.AddAnnotation(Fixed.CreateAnnotation(1, Fixed.FirstWord));
        var (viewer, _, service) = Create();

        service.Enable(store);
        Host.RunBackground(viewer);

        await Assert.That(Fixed.Highlighted(Fixed.PageLayer(viewer), DefaultHighlight).Count).IsEqualTo(1);
    }

    /// <summary>Going to the next page highlights the annotations of that page and removes those of the page that left, and going back reverses it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnnotationsAreLoadedAndUnloadedAsThePagesChange()
    {
        var store = Host.CreateStore();
        var first = Fixed.CreateAnnotation(0, Fixed.FirstWord);
        var second = Fixed.CreateAnnotation(1, Fixed.FirstWord);
        store.AddAnnotation(first);
        store.AddAnnotation(second);
        var (viewer, grid, service) = Create();
        service.Enable(store);
        Host.RunBackground(viewer);

        viewer.NextPage();
        Fixed.Layout(grid);
        Host.RunBackground(viewer);

        await Assert.That(Fixed.Highlighted(Fixed.PageLayer(viewer), DefaultHighlight).Count).IsEqualTo(1);
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, second)).IsNotNull();

        // As in WPF, GetAnchorInfo resolves an annotation from the document, on a page that is not shown too.
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, first)).IsNotNull();

        viewer.PreviousPage();
        Fixed.Layout(grid);
        Host.RunBackground(viewer);

        await Assert.That(Fixed.Highlighted(Fixed.PageLayer(viewer), DefaultHighlight).Count).IsEqualTo(1);
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, first)).IsNotNull();
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, second)).IsNotNull();
    }

    /// <summary>Disabling the service removes the highlights of the shown page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisablingTheServiceRemovesTheHighlightsOfTheShownPage()
    {
        var store = Host.CreateStore();
        store.AddAnnotation(Fixed.CreateAnnotation(0, Fixed.FirstWord));
        var (viewer, _, service) = Create();
        service.Enable(store);
        Host.RunBackground(viewer);
        await Assert.That(Fixed.Highlighted(Fixed.PageLayer(viewer), DefaultHighlight).Count).IsEqualTo(1);

        service.Disable();

        await Assert.That(Fixed.Highlighted(Fixed.PageLayer(viewer), DefaultHighlight).Count).IsEqualTo(0);
    }

    /// <summary>A page viewer of a flow document attaches the notes of the page that it shows, and loads and unloads them as the page changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AFlowPageViewerAttachesOnlyTheNotesOfTheShownPage()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = SingleColumnWidth;
        for (var i = 0; i < ManyParagraphs; i++)
        {
            document.Blocks.Add(new Paragraph(new Run(Host.FirstText)) { Margin = new(0) });
        }

        var lastRun = (Run)((Paragraph)document.Blocks.LastBlock).Inlines.FirstInline;
        var lastOffset = document.ContentStart.DocumentStart.GetOffsetToPosition(lastRun.ContentStart);
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = document });
        await Assert.That(viewer.PageCount).IsGreaterThan(1);
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        store.AddAnnotation(CreateNote(Host.Segment(0, Host.Alpha.Length)));
        store.AddAnnotation(CreateNote($"{lastOffset},{lastOffset + Host.Alpha.Length}"));

        service.Enable(store);
        Host.RunBackground(viewer);
        var layer = AdornerLayer.GetAdornerLayer(viewer)!;
        await Assert.That(Fixed.FindAll<StickyNoteControl>(layer).Count).IsEqualTo(1);

        viewer.LastPage();
        Host.Layout(viewer);
        Host.RunBackground(viewer);
        await Assert.That(Fixed.FindAll<StickyNoteControl>(layer).Count).IsEqualTo(1);

        viewer.FirstPage();
        Host.Layout(viewer);
        Host.RunBackground(viewer);
        await Assert.That(Fixed.FindAll<StickyNoteControl>(layer).Count).IsEqualTo(1);
    }

    /// <summary>A note whose anchor spans pages is attached on the pages that show part of it, with a partial level: it is hidden where its start is not shown, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ANoteThatSpansPagesIsAttachedWithAPartialLevelOnTheLaterPages()
    {
        var document = Host.CreateDocument();
        document.ColumnWidth = SingleColumnWidth;
        for (var i = 0; i < ManyParagraphs; i++)
        {
            document.Blocks.Add(new Paragraph(new Run(Host.FirstText)) { Margin = new(0) });
        }

        var lastRun = (Run)((Paragraph)document.Blocks.LastBlock).Inlines.FirstInline;
        var lastOffset = document.ContentStart.DocumentStart.GetOffsetToPosition(lastRun.ContentStart);
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = document });
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        store.AddAnnotation(CreateNote(Host.Segment(0, lastOffset + Host.Alpha.Length)));

        service.Enable(store);
        Host.RunBackground(viewer);
        var layer = AdornerLayer.GetAdornerLayer(viewer)!;
        var onFirst = Fixed.FindAll<StickyNoteControl>(layer);

        viewer.LastPage();
        Host.Layout(viewer);
        Host.RunBackground(viewer);
        var onLast = Fixed.FindAll<StickyNoteControl>(layer);

        await Assert.That(onFirst.Count).IsEqualTo(1);
        await Assert.That(onFirst[0].Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(onLast.Count).IsEqualTo(1);
        await Assert.That(onLast[0].Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Creates a text sticky note over a range of the flow document of the tests.</summary>
    /// <param name="segment">The value of the segment item.</param>
    /// <returns>The annotation.</returns>
    private static Annotation CreateNote(string segment)
    {
        Annotation note = new(new System.Xml.XmlQualifiedName("TextStickyNote", Host.BaseNamespace));
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(Host.CreateLocator(Host.FlowDocumentId, segment));
        note.Anchors.Add(anchor);
        return note;
    }

    /// <summary>Creates a viewer of a document of two pages, hosted and laid out, and a service that is not enabled.</summary>
    /// <returns>The viewer, the grid that hosts it and the service.</returns>
    private static (DocumentViewer Viewer, Grid Grid, AnnotationService Service) Create()
    {
        var viewer = new DocumentViewer { Document = Fixed.CreateDocument(Fixed.TwoPages) };
        var grid = Fixed.HostViewer(viewer);
        return (viewer, grid, new(viewer));
    }
}
#endif
