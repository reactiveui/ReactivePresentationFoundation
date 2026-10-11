// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks the operations of <see cref="AnnotationHelper"/> on the selection of a viewer.</summary>
[NotInParallel]
public sealed class AnnotationHelperTests
{
    /// <summary>The author of the annotations of the tests.</summary>
    private const string Author = "Ada";

    /// <summary>The opacity of the brush of the colour test.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The number of annotations that the sticky note test creates.</summary>
    private const int NoteCount = 2;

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

    /// <summary>A highlight has the highlight type, the author, a colour cargo with the opacity applied to the alpha, and is added to the store.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightHasTheTypeTheAuthorAndTheColour()
    {
        var (viewer, service, store) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);

        var highlight = AnnotationHelper.CreateHighlightForSelection(service, Author, new SolidColorBrush(Colors.Yellow) { Opacity = HalfOpacity });

        await Assert.That(highlight.AnnotationType).IsEqualTo(new("Highlight", Host.BaseNamespace));
        await Assert.That(highlight.Authors[0]).IsEqualTo(Author);
        await Assert.That(highlight.Cargos[0].Name).IsEqualTo("Highlight");
        var colors = highlight.Cargos[0].Contents[0];
        await Assert.That(colors.LocalName).IsEqualTo("Colors");
        await Assert.That(colors.NamespaceURI).IsEqualTo(Host.BaseNamespace);
        await Assert.That(colors.GetAttribute("Background")).IsEqualTo("#7FFFFF00");
        await Assert.That(store.GetAnnotation(highlight.Id)).IsSameReferenceAs(highlight);
        await Assert.That(viewer.Selection.IsEmpty).IsTrue();
    }

    /// <summary>A highlight without a brush has no colour cargo, and one with a brush that is not a solid colour is rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightNeedsASolidColourBrushOrNone()
    {
        var (viewer, service, _) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);

        await Assert.That(() => AnnotationHelper.CreateHighlightForSelection(service, null!, new LinearGradientBrush())).ThrowsExactly<ArgumentException>();
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);

        await Assert.That(highlight.Cargos.Count).IsEqualTo(0);
        await Assert.That(highlight.Authors.Count).IsEqualTo(0);
    }

    /// <summary>The operations check their service and need a selection that is not empty.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheOperationsCheckTheServiceAndTheSelection()
    {
        var (viewer, service, _) = Create();
        AnnotationService unused = new(Host.Host(new FlowDocumentScrollViewer()));

        await Assert.That(static () => AnnotationHelper.CreateHighlightForSelection(null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => AnnotationHelper.CreateTextStickyNoteForSelection(unused, null!)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => AnnotationHelper.CreateHighlightForSelection(service, null!, null!)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => AnnotationHelper.CreateInkStickyNoteForSelection(service, null!)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => AnnotationHelper.ClearHighlightsForSelection(service)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => AnnotationHelper.GetAnchorInfo(service, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(viewer.Selection.IsEmpty).IsTrue();
    }

    /// <summary>Sticky notes have the type of their kind and the author, and the selection is collapsed after one is created.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StickyNotesHaveTheTypeOfTheirKind()
    {
        var (viewer, service, store) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);

        var text = AnnotationHelper.CreateTextStickyNoteForSelection(service, Author);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);
        var ink = AnnotationHelper.CreateInkStickyNoteForSelection(service, null!);

        await Assert.That(text.AnnotationType).IsEqualTo(new("TextStickyNote", Host.BaseNamespace));
        await Assert.That(text.Authors[0]).IsEqualTo(Author);
        await Assert.That(ink.AnnotationType).IsEqualTo(new("InkStickyNote", Host.BaseNamespace));
        await Assert.That(ink.Authors.Count).IsEqualTo(0);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(NoteCount);
        await Assert.That(viewer.Selection.IsEmpty).IsTrue();
    }

    /// <summary>Clearing the highlights inside a highlight splits it into the parts that the selection does not cover.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheMiddleOfAHighlightSplitsIt()
    {
        var (viewer, service, _) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.FirstText.Length);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(viewer.Selection, 0, Host.AlphaSpace.Length, Host.Beta.Length);

        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(Host.Segments(highlight)).IsEquivalentTo([Host.Segment(0, Host.AlphaSpace.Length), Host.Segment(Host.AlphaBeta.Length, Host.FirstText.Length)]);
    }

    /// <summary>Clearing the start of a highlight trims it, and clearing all of it deletes it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheEdgesTrimsAndClearingAllDeletes()
    {
        var (viewer, service, store) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.AlphaBeta.Length);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.AlphaSpace.Length);

        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(Host.Segments(highlight)).IsEquivalentTo([Host.Segment(Host.AlphaSpace.Length, Host.AlphaBeta.Length)]);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.FirstText.Length);
        AnnotationHelper.ClearHighlightsForSelection(service);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(0);
    }

    /// <summary>Clearing highlights leaves the highlights that the selection does not touch and the notes.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearingLeavesWhatTheSelectionDoesNotTouch()
    {
        var (viewer, service, store) = Create();
        _ = Host.SelectText(viewer.Selection, 1, 0, Host.Delta.Length);
        var far = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);
        var note = AnnotationHelper.CreateTextStickyNoteForSelection(service, null!);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);

        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(store.GetAnnotation(far.Id)).IsNotNull();
        await Assert.That(store.GetAnnotation(note.Id)).IsNotNull();
    }

    /// <summary>A new highlight trims the highlights that it overlaps.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ANewHighlightTrimsTheOnesItOverlaps()
    {
        var (viewer, service, _) = Create();
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.AlphaBeta.Length);
        var first = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(viewer.Selection, 0, Host.AlphaSpace.Length, Host.BetaGamma.Length);

        var second = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);

        await Assert.That(Host.Segments(first)).IsEquivalentTo([Host.Segment(0, Host.AlphaSpace.Length)]);
        await Assert.That(Host.Segments(second)).IsEquivalentTo([Host.Segment(Host.AlphaSpace.Length, Host.FirstText.Length)]);
    }

    /// <summary>Deleting the text notes deletes only the text notes that the selection covers or touches.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DeletingTextNotesLeavesInkNotesAndHighlights()
    {
        var (viewer, service, store) = Create();
        var selection = viewer.Selection;
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        var text = AnnotationHelper.CreateTextStickyNoteForSelection(service, null!);
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        var ink = AnnotationHelper.CreateInkStickyNoteForSelection(service, null!);
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        var highlight = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(selection, 0, 0, Host.FirstText.Length);
        AnnotationHelper.DeleteTextStickyNotesForSelection(service);

        await Assert.That(store.GetAnnotation(text.Id)).IsNull();
        await Assert.That(store.GetAnnotation(ink.Id)).IsNotNull();
        await Assert.That(store.GetAnnotation(highlight.Id)).IsNotNull();
        AnnotationHelper.DeleteInkStickyNotesForSelection(service);
        await Assert.That(store.GetAnnotation(ink.Id)).IsNull();
    }

    /// <summary>A note that the selection does not reach is not deleted.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NotesOutsideTheSelectionAreKept()
    {
        var (viewer, service, store) = Create();
        var selection = viewer.Selection;
        _ = Host.SelectText(selection, 0, Host.AlphaSpace.Length, Host.Beta.Length);
        var note = AnnotationHelper.CreateTextStickyNoteForSelection(service, null!);
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);

        AnnotationHelper.DeleteTextStickyNotesForSelection(service);

        await Assert.That(store.GetAnnotation(note.Id)).IsNotNull();
    }

    /// <summary>The anchor information of an annotation gives the annotation, its anchor and the resolved text anchor.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnchorInformationResolvesTheFirstAnchor()
    {
        var (viewer, service, _) = Create();
        _ = Host.SelectText(viewer.Selection, 1, 0, Host.Delta.Length);
        var note = AnnotationHelper.CreateTextStickyNoteForSelection(service, null!);

        var info = AnnotationHelper.GetAnchorInfo(service, note);

        await Assert.That(info).IsNotNull();
        await Assert.That(info!.Annotation).IsSameReferenceAs(note);
        await Assert.That(info.Anchor).IsSameReferenceAs(note.Anchors[0]);
        var anchor = (TextAnchor)info.ResolvedAnchor!;
        await Assert.That(new TextRange((TextPointer)anchor.BoundingStart, (TextPointer)anchor.BoundingEnd).Text).IsEqualTo(Host.Delta);
    }

    /// <summary>Creates a viewer with a service and a store.</summary>
    /// <returns>The viewer, the service and the store.</returns>
    private static (FlowDocumentPageViewer Viewer, AnnotationService Service, XmlStreamStore Store) Create()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        return (viewer, service, store);
    }
}
#endif
