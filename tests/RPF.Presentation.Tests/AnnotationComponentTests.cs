// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Media;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the components of annotations are created, hosted in the adorner layer of the annotated viewer and removed again.</summary>
[NotInParallel]
public sealed class AnnotationComponentTests
{
    /// <summary>The number of notes or highlights that the tests create.</summary>
    private const int Pair = 2;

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

    /// <summary>A highlight annotation is hosted in the adorner layer, and leaves it when the annotation is deleted or the service is disabled.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AHighlightIsHostedInTheAdornerLayerUntilItIsDeleted()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        var before = AdornerCount(Host.Root(viewer));
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        var first = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        _ = Host.SelectText(viewer.Selection!, 1, 0, Host.Delta.Length);
        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        Host.Layout(viewer);
        await Assert.That(AdornerCount(Host.Root(viewer))).IsEqualTo(before + Pair);

        _ = store.DeleteAnnotation(first.Id);
        await Assert.That(AdornerCount(Host.Root(viewer))).IsEqualTo(before + 1);
        service.Disable();

        await Assert.That(AdornerCount(Host.Root(viewer))).IsEqualTo(before);
    }

    /// <summary>Highlights that are loaded with the service are hosted too, in a flow document page viewer as well.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HighlightsOfTheStoreAreHostedInAPageViewer()
    {
        var viewer = Host.Host(new FlowDocumentPageViewer { Document = Host.CreateDocument() });
        var before = AdornerCount(Host.Root(viewer));
        AnnotationService service = new(viewer);
        var store = Host.CreateStore();
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(0, Host.Alpha.Length)));
        store.AddAnnotation(Host.CreateHighlight(Host.FlowDocumentId, Host.Segment(Host.AlphaSpace.Length, Host.AlphaBeta.Length)));

        service.Enable(store);
        Host.RunBackground(viewer);
        Host.Layout(viewer);

        await Assert.That(AdornerCount(Host.Root(viewer))).IsEqualTo(before + Pair);
    }

    /// <summary>A text sticky note annotation gets a text sticky note control, and an ink sticky note annotation an ink one.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StickyNotesGetStickyNoteControlsOfTheirType()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        var store = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        var text = AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");
        _ = Host.SelectText(viewer.Selection!, 1, 0, Host.Delta.Length);
        var ink = AnnotationHelper.CreateInkStickyNoteForSelection(service, "Grace");
        Host.Layout(viewer);

        var notes = FindAll<StickyNoteControl>(Host.Root(viewer));

        await Assert.That(notes.Count).IsEqualTo(Pair);
        await Assert.That(notes.Exists(static note => note.StickyNoteType == StickyNoteType.Text && note.Author == "Ada")).IsTrue();
        await Assert.That(notes.Exists(static note => note.StickyNoteType == StickyNoteType.Ink && note.Author == "Grace")).IsTrue();
        _ = store.DeleteAnnotation(text.Id);
        _ = store.DeleteAnnotation(ink.Id);
        await Assert.That(FindAll<StickyNoteControl>(Host.Root(viewer)).Count).IsEqualTo(0);
    }

    /// <summary>The anchor of a sticky note is highlighted in the colour that sticky notes use.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TheAnchorOfAStickyNoteIsHighlighted()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");
        Host.Layout(viewer);

        var count = 0;
        foreach (var command in Host.Draw(viewer))
        {
            if (command is RectangleDrawCommand { Brush: SolidColorBrush brush } && brush.Color == Color.FromArgb(0x33, 0x80, 0xFF, 0x80))
            {
                count++;
            }
        }

        await Assert.That(count).IsEqualTo(Host.Alpha.Length);
    }

    /// <summary>Sticky notes are above the highlights in the adorner layer, whichever annotation was created first.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StickyNotesAreAboveTheHighlights()
    {
        var viewer = Host.Host(new FlowDocumentScrollViewer { Document = Host.CreateDocument() });
        AnnotationService service = new(viewer);
        _ = Host.Enable(service, viewer);
        _ = Host.SelectText(viewer.Selection!, 0, 0, Host.Alpha.Length);
        _ = AnnotationHelper.CreateTextStickyNoteForSelection(service, "Ada");
        _ = Host.SelectText(viewer.Selection!, 1, 0, Host.Delta.Length);
        _ = AnnotationHelper.CreateHighlightForSelection(service, null!, null!);
        Host.Layout(viewer);
        var layer = LayerOf(FindAll<StickyNoteControl>(Host.Root(viewer))[0]);
        var seenNote = false;
        var others = 0;

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(layer); index++)
        {
            var inner = VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(layer, index), 0);
            seenNote |= inner is StickyNoteControl;
            others += inner is StickyNoteControl ? 0 : 1;
            await Assert.That(seenNote && inner is not StickyNoteControl).IsFalse();
        }

        await Assert.That(seenNote).IsTrue();
        await Assert.That(others).IsGreaterThan(1);
    }

    /// <summary>Gets the adorner layer that hosts an annotation component: the layer of the scroll content presenter around the annotated content, as in WPF.</summary>
    /// <param name="component">An element of the component.</param>
    /// <returns>The adorner layer above the element.</returns>
    private static AdornerLayer LayerOf(DependencyObject component)
    {
        var current = component;
        while (current is not AdornerLayer)
        {
            current = VisualTreeHelper.GetParent(current)!;
        }

        return (AdornerLayer)current;
    }

    /// <summary>Counts the adorners of the adorner layers below an element.</summary>
    /// <param name="root">The element.</param>
    /// <returns>The number of adorners.</returns>
    private static int AdornerCount(DependencyObject root)
    {
        var count = 0;
        foreach (var layer in FindAll<AdornerLayer>(root))
        {
            count += VisualTreeHelper.GetChildrenCount(layer);
        }

        return count;
    }

    /// <summary>Collects the elements of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="root">The element.</param>
    /// <returns>The elements, in tree order.</returns>
    private static List<T> FindAll<T>(DependencyObject root)
        where T : DependencyObject
    {
        List<T> found = [];
        Collect(root, found);
        return found;
    }

    /// <summary>Adds the elements of a type below an element to a list.</summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="root">The element.</param>
    /// <param name="found">The list.</param>
    private static void Collect<T>(DependencyObject root, List<T> found)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                found.Add(match);
            }

            Collect(child, found);
        }
    }
}
#endif
