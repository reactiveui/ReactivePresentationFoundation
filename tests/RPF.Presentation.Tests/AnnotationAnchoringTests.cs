// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks how annotations are anchored to the text of flow documents: the locators that are generated for a selection and the anchors that locators resolve to.</summary>
[NotInParallel]
public sealed class AnnotationAnchoringTests
{
    /// <summary>The number of parts of a locator that has a data id part and a character range part.</summary>
    private const int TwoParts = 2;

    /// <summary>The index of the last character of the first paragraph, after the text offset.</summary>
    private const int FirstTextEnd = 16;

    /// <summary>The index of the first character of the last word of the first paragraph.</summary>
    private const int GammaStart = 11;

    /// <summary>An offset that is beyond the text of the document.</summary>
    private const string BeyondSegment = "5000,5010";

#if !NATIVE_WPF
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
#endif

    /// <summary>A selection in a scroll viewer is described by the data id of the viewer and the symbol offsets of the text.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ASelectionInAScrollViewerIsDescribedByDataIdAndCharacterRange()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);

        var annotation = AnnotationHelper.CreateHighlightForSelection(service, "Ada", new SolidColorBrush(Colors.Yellow));

        var locator = Host.FirstLocator(annotation);
        await Assert.That(locator.Parts.Count).IsEqualTo(TwoParts);
        await Assert.That(locator.Parts[0].PartType).IsEqualTo(new("DataId", Host.BaseNamespace));
        await Assert.That(locator.Parts[0].NameValuePairs["Value"]).IsEqualTo(Host.FlowDocumentId);
        await Assert.That(locator.Parts[1].PartType).IsEqualTo(new("CharacterRange", Host.BaseNamespace));
        await Assert.That(Host.Segments(annotation)).IsEquivalentTo([Host.Segment(0, Host.Alpha.Length)]);
    }

    /// <summary>A selection in a page viewer over two paragraphs counts the symbols between the paragraphs.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ASelectionInAPageViewerSpansParagraphs()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        var selection = viewer.Selection;
        var first = Host.SelectText(selection, 0, Host.AlphaSpace.Length, Host.Beta.Length);
        var second = Host.SelectText(selection, 1, 0, Host.Delta.Length);
        selection.Select(first.Start, second.End);

        var annotation = AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");

        await Assert.That(Host.Segments(annotation)).IsEquivalentTo([$"{Host.OffsetOf(first.Start)},{Host.OffsetOf(second.End)}"]);
        await Assert.That(Host.OffsetOf(second.Start) - Host.OffsetOf(first.End)).IsEqualTo(" gamma".Length + Host.ParagraphGap);
    }

    /// <summary>The anchor of a locator that was stored resolves to the same text in another viewer of the same document.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AStoredAnchorResolvesInAnotherViewer()
    {
        var first = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService firstService = new(first);
        var store = Host.Enable(firstService, first);
        _ = Host.SelectText(first.Selection!, 0, Host.AlphaSpace.Length, Host.Beta.Length);
        var annotation = AnnotationHelper.CreateHighlightForSelection(firstService, null!, null!);
        var second = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService secondService = new(second);
        secondService.Enable(store);

        var info = AnnotationHelper.GetAnchorInfo(secondService, annotation);

        await Assert.That(info).IsNotNull();
        var anchor = (TextAnchor)info!.ResolvedAnchor!;
        await Assert.That(new TextRange((TextPointer)anchor.BoundingStart, (TextPointer)anchor.BoundingEnd).Text).IsEqualTo(Host.Beta);
        await Assert.That(info.Annotation).IsSameReferenceAs(annotation);
        await Assert.That(info.Anchor).IsSameReferenceAs(annotation.Anchors[0]);
    }

    /// <summary>A locator with several segments resolves to an anchor that spans from the first to the last segment.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ALocatorWithSeveralSegmentsResolves()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        var annotation = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length), Host.Segment(GammaStart, FirstTextEnd));
        service.Store!.AddAnnotation(annotation);

        var info = AnnotationHelper.GetAnchorInfo(service, annotation);

        var anchor = (TextAnchor)info!.ResolvedAnchor!;
        await Assert.That(Host.OffsetOf((TextPointer)anchor.BoundingStart)).IsEqualTo(Host.TextOffset);
        await Assert.That(Host.OffsetOf((TextPointer)anchor.BoundingEnd)).IsEqualTo(Host.TextOffset + FirstTextEnd);
    }

    /// <summary>Two queries for one stored highlight give equal flow anchors, whose hash code is the identity hash code of the object, as in WPF.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheAnchorsOfOneFlowHighlightAreEqualWithIdentityHashCodes()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        var annotation = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        service.Store!.AddAnnotation(annotation);

        var first = (TextAnchor)AnnotationHelper.GetAnchorInfo(service, annotation)!.ResolvedAnchor!;
        var second = (TextAnchor)AnnotationHelper.GetAnchorInfo(service, annotation)!.ResolvedAnchor!;

        await Assert.That(first).IsNotSameReferenceAs(second);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(first));
        await Assert.That(second.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(second));
    }

    /// <summary>A locator that names another data id, or an offset beyond the text, does not resolve.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ALocatorThatDoesNotMatchTheContentIsUnresolved()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        var otherId = Host.CreateHighlight("OtherDocument", Host.Segment(0, Host.Alpha.Length));
        var beyond = Host.CreateHighlight(Host.FlowDocumentId, BeyondSegment);

        await Assert.That(AnnotationHelper.GetAnchorInfo(service, otherId)).IsNull();
        await Assert.That(AnnotationHelper.GetAnchorInfo(service, beyond)).IsNull();
    }

    /// <summary>A locator is generated and resolved for a flow document reader, through the viewer that it shows.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AReaderAnchorsToTheViewerThatItShows()
    {
        var reader = Host.Host(new FlowDocumentReader { Document = Host.CreateDocument(), ViewingMode = FlowDocumentReaderViewingMode.Scroll });
        AnnotationService service = new(reader);
        _ = Host.Enable(service, reader);
        _ = Host.SelectText(reader.Selection!, 0, 0, Host.Alpha.Length);

        var annotation = AnnotationHelper.CreateHighlightForSelection(service, "Ada", null!);

        await Assert.That(Host.Segments(annotation)).IsEquivalentTo([Host.Segment(0, Host.Alpha.Length)]);
        var info = AnnotationHelper.GetAnchorInfo(service, annotation);
        var anchor = (TextAnchor)info!.ResolvedAnchor!;
        await Assert.That(Host.OffsetOf((TextPointer)anchor.BoundingEnd)).IsEqualTo(Host.TextOffset + Host.Alpha.Length);
    }
}
