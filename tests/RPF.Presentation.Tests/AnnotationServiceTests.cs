// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks the annotation service: enabling and disabling, the rule of one service per subtree, following the store and the routed commands of the viewers.</summary>
[NotInParallel]
public sealed class AnnotationServiceTests
{
    /// <summary>The number of annotations that the create commands add.</summary>
    private const int CreatedCount = 3;

    /// <summary>The index of the first character of the last word of the first paragraph.</summary>
    private const int GammaStart = 11;

    /// <summary>The index of the first character that the second highlight covers.</summary>
    private const int SecondStart = 13;

    /// <summary>The index after the last character of the first paragraph.</summary>
    private const int FirstTextEnd = 16;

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

    /// <summary>Enabling connects the service to the store and the viewer, and disabling removes it from the viewer.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EnableAndDisableConnectTheViewerAndTheStore()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);

        await Assert.That(service.IsEnabled).IsFalse();
        await Assert.That(service.Store).IsNull();
        var store = Host.Enable(service, viewer);

        await Assert.That(service.IsEnabled).IsTrue();
        await Assert.That(service.Store).IsSameReferenceAs(store);
        await Assert.That(AnnotationService.GetService(viewer)).IsSameReferenceAs(service);
        service.Disable();
        await Assert.That(service.IsEnabled).IsFalse();
        await Assert.That(AnnotationService.GetService(viewer)).IsNull();
    }

    /// <summary>A service cannot be enabled twice, or disabled when it is not enabled, and a store is required.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EnableAndDisableCheckTheState()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);

        await Assert.That(service.Disable).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => service.Enable(null!)).ThrowsExactly<ArgumentNullException>();
        _ = Host.Enable(service, viewer);
        await Assert.That(() => service.Enable(Host.CreateStore())).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Only one service can be enabled on a viewer, and none can be enabled above or below a viewer that has one.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OnlyOneServiceIsEnabledPerSubtree()
    {
        var reader = Host.Host(new FlowDocumentReader { Document = Host.CreateDocument(), ViewingMode = FlowDocumentReaderViewingMode.Scroll });
        var inner = Host.Find<FlowDocumentScrollViewer>(reader)!;
        AnnotationService readerService = new(reader);
        AnnotationService second = new(reader);
        AnnotationService innerService = new(inner);
        readerService.Enable(Host.CreateStore());

        await Assert.That(() => second.Enable(Host.CreateStore())).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => innerService.Enable(Host.CreateStore())).ThrowsExactly<InvalidOperationException>();
        readerService.Disable();
        innerService.Enable(Host.CreateStore());
        await Assert.That(() => readerService.Enable(Host.CreateStore())).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Annotations of the store that resolve in the document are loaded when the service is enabled.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnnotationsOfTheStoreAreLoadedWhenTheServiceIsEnabled()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(GammaStart, FirstTextEnd)));
        service.Enable(store);
        Host.RunBackground(viewer);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);

        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(store.GetAnnotations().Count).IsEqualTo(1);
    }

    /// <summary>An annotation that is added to the store while the service is enabled is attached, and one that is deleted is detached.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddedAndDeletedAnnotationsFollowTheStore()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        store.AddAnnotation(highlight);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);

        AnnotationHelper.ClearHighlightsForSelection(service);
        await Assert.That(store.GetAnnotation(highlight.Id)).IsNull();
        store.AddAnnotation(highlight);
        _ = store.DeleteAnnotation(highlight.Id);

        await Assert.That(() => store.AddAnnotation(highlight)).ThrowsNothing();
    }

    /// <summary>A change of the anchor of an annotation is followed: the annotation is attached to its new range.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AChangedAnchorIsResolvedAgain()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        store.AddAnnotation(highlight);

        highlight.Anchors[0].ContentLocators.Clear();
        highlight.Anchors[0].ContentLocators.Add(Host.CreateLocator(Host.FlowDocumentId, Host.Segment(SecondStart, FirstTextEnd)));
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        AnnotationHelper.ClearHighlightsForSelection(service);
        await Assert.That(store.GetAnnotation(highlight.Id)).IsNotNull();
        _ = Host.SelectText(viewer.Selection!, 0, Host.AlphaBetaSpace.Length, Host.Gamma.Length);
        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(store.GetAnnotation(highlight.Id)).IsNull();
    }

    /// <summary>A disabled service no longer reads or writes the viewer: the helper refuses it.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ADisabledServiceIsRefusedByTheHelper()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        service.Disable();

        await Assert.That(() => AnnotationHelper.CreateHighlightForSelection(service, null!, null!)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>The viewer loads the annotations again when it shows another document.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AnotherDocumentOfTheViewerLoadsItsAnnotations()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer());
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        var highlight = Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length));
        store.AddAnnotation(highlight);
        service.Enable(store);
        Host.RunBackground(viewer);

        viewer.Document = Host.CreateDocument();
        Host.Layout(viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);

        // The annotations of the new document are loaded by a background dispatcher operation, so they are not attached yet.
        AnnotationHelper.ClearHighlightsForSelection(service);
        await Assert.That(store.GetAnnotation(highlight.Id)).IsSameReferenceAs(highlight);

        Host.RunBackground(viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        AnnotationHelper.ClearHighlightsForSelection(service);

        await Assert.That(store.GetAnnotation(highlight.Id)).IsNull();
    }

    /// <summary>The commands are enabled on a viewer with a service: those that need a selection need one that is not empty.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheCommandsFollowTheServiceAndTheSelection()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);

        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsFalse();
        await Assert.That(AnnotationService.DeleteAnnotationsCommand.CanExecute(null, viewer)).IsFalse();
        _ = Host.Enable(service, viewer);
        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsFalse();
        await Assert.That(AnnotationService.ClearHighlightsCommand.CanExecute(null, viewer)).IsFalse();
        await Assert.That(AnnotationService.DeleteStickyNotesCommand.CanExecute(null, viewer)).IsTrue();
        await Assert.That(AnnotationService.DeleteAnnotationsCommand.CanExecute(null, viewer)).IsTrue();
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        await Assert.That(AnnotationService.CreateHighlightCommand.CanExecute(null, viewer)).IsTrue();
        await Assert.That(AnnotationService.CreateTextStickyNoteCommand.CanExecute(null, viewer)).IsTrue();
        await Assert.That(AnnotationService.CreateInkStickyNoteCommand.CanExecute(null, viewer)).IsTrue();
        await Assert.That(AnnotationService.ClearHighlightsCommand.CanExecute(null, viewer)).IsTrue();
    }

    /// <summary>The create commands add an annotation of their kind to the store, with the parameter as the colour or the author.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheCreateCommandsAddAnnotationsToTheStore()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection, 0, 0, Host.Alpha.Length);
        AnnotationService.CreateHighlightCommand.Execute(new SolidColorBrush(Colors.Red), viewer);
        _ = Host.SelectText(viewer.Selection, 0, Host.AlphaSpace.Length, Host.Beta.Length);
        AnnotationService.CreateTextStickyNoteCommand.Execute("Grace", viewer);
        _ = Host.SelectText(viewer.Selection, 1, 0, Host.Delta.Length);
        AnnotationService.CreateInkStickyNoteCommand.Execute("Linus", viewer);

        var annotations = store.GetAnnotations();

        await Assert.That(annotations.Count).IsEqualTo(CreatedCount);
        await Assert.That(annotations[0].AnnotationType.Name).IsEqualTo("Highlight");
        await Assert.That(annotations[0].Cargos[0].Contents[0].GetAttribute("Background")).IsEqualTo("#FFFF0000");
        await Assert.That(annotations[1].AnnotationType.Name).IsEqualTo("TextStickyNote");
        await Assert.That(annotations[1].Authors[0]).IsEqualTo("Grace");
        await Assert.That(annotations[2].AnnotationType.Name).IsEqualTo("InkStickyNote");
        await Assert.That(annotations[2].Authors[0]).IsEqualTo("Linus");
    }

    /// <summary>The delete commands remove the notes, and for annotations also the highlights, over the selection.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheDeleteCommandsRemoveAnnotationsOverTheSelection()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        var selection = viewer.Selection;
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateInkStickyNoteForSelection(service, "Ada");
        _ = Host.SelectText(selection, 0, 0, Host.Alpha.Length);

        AnnotationService.DeleteStickyNotesCommand.Execute(null, viewer);
        await Assert.That(store.GetAnnotations().Count).IsEqualTo(1);
        AnnotationService.DeleteAnnotationsCommand.Execute(null, viewer);

        await Assert.That(store.GetAnnotations().Count).IsEqualTo(0);
    }
}
