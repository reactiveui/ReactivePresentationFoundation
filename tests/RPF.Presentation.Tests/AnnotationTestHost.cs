// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;
using System.Windows.Documents;
using System.Windows.Threading;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Builds the flow documents, viewers and stores that the annotation tests use.</summary>
internal static class AnnotationTestHost
{
    /// <summary>The font size, which is the height of a line with the test text measurer.</summary>
    internal const double LineHeight = 10;

    /// <summary>The width of the hosted viewers.</summary>
    internal const double HostWidth = 600;

    /// <summary>The height of the hosted viewers.</summary>
    internal const double HostHeight = 300;

    /// <summary>The first word of the first paragraph.</summary>
    internal const string Alpha = "alpha";

    /// <summary>The first word and a space.</summary>
    internal const string AlphaSpace = "alpha ";

    /// <summary>The first two words.</summary>
    internal const string AlphaBeta = "alpha beta";

    /// <summary>The first two words and a space.</summary>
    internal const string AlphaBetaSpace = "alpha beta ";

    /// <summary>The second word of the first paragraph.</summary>
    internal const string Beta = "beta";

    /// <summary>The last two words of the first paragraph.</summary>
    internal const string BetaGamma = "beta gamma";

    /// <summary>The last word of the first paragraph.</summary>
    internal const string Gamma = "gamma";

    /// <summary>The first word of the second paragraph.</summary>
    internal const string Delta = "delta";

    /// <summary>The text of the first paragraph of the test document.</summary>
    internal const string FirstText = "alpha beta gamma";

    /// <summary>The text of the second paragraph of the test document.</summary>
    internal const string SecondText = "delta epsilon zeta";

    /// <summary>The data id that the flow document viewers give themselves.</summary>
    internal const string FlowDocumentId = "FlowDocument";

    /// <summary>The namespace of the base schema of annotations.</summary>
    internal const string BaseNamespace = "http://schemas.microsoft.com/windows/annotations/2003/11/base";

    /// <summary>The offset of the first character of the first paragraph: the symbols of the paragraph and the run that start before it.</summary>
    internal const int TextOffset = 2;

    /// <summary>The number of symbols between the end of a paragraph text and the start of the text of the next paragraph.</summary>
    internal const int ParagraphGap = 4;

    /// <summary>Creates a flow document with two paragraphs.</summary>
    /// <returns>The document.</returns>
    internal static FlowDocument CreateDocument()
    {
        var document = new FlowDocument { FontSize = LineHeight };
        document.Blocks.Add(new Paragraph(new Run(FirstText)) { Margin = new(0) });
        document.Blocks.Add(new Paragraph(new Run(SecondText)) { Margin = new(0) });
        return document;
    }

    /// <summary>Hosts a viewer in a grid in an adorner decorator, which gives it the adorner layer that a window gives, and lays it out.</summary>
    /// <typeparam name="T">The type of the viewer.</typeparam>
    /// <param name="viewer">The viewer to host.</param>
    /// <returns>The viewer that was hosted.</returns>
    internal static T Host<T>(T viewer)
        where T : FrameworkElement
    {
        var host = new Grid { Width = HostWidth, Height = HostHeight };
        _ = host.Children.Add(viewer);
        _ = new AdornerDecorator { Child = host };

#if !NATIVE_WPF
        // The text boxes of sticky notes ask the clipboard whether they can paste.
        _ = InMemoryClipboardBackend.Install();
#endif
        Layout(viewer);
        return viewer;
    }

    /// <summary>Measures and arranges the adorner decorator that holds the grid that hosts a viewer again.</summary>
    /// <param name="viewer">The viewer.</param>
    internal static void Layout(FrameworkElement viewer)
    {
        var host = (UIElement)((Grid)viewer.Parent).Parent;
        host.InvalidateMeasure();
        host.Measure(new(HostWidth, HostHeight));
        host.Arrange(new(0, 0, HostWidth, HostHeight));
        host.UpdateLayout();
    }

    /// <summary>Gets the adorner decorator that holds a hosted viewer, whose adorner layer holds the components of the annotations.</summary>
    /// <param name="viewer">The hosted viewer.</param>
    /// <returns>The decorator.</returns>
    internal static DependencyObject Root(FrameworkElement viewer) => ((Grid)viewer.Parent).Parent;

#if !NATIVE_WPF
    /// <summary>Records what a visual and the visuals below it draw, each in its own coordinates.</summary>
    /// <param name="root">The visual.</param>
    /// <returns>The drawing commands, the ones of a visual before those of its children.</returns>
    internal static List<DrawCommand> Draw(Visual root)
    {
        using DrawingRecorder drawing = new();
        Record(root, drawing);
        return [.. drawing.Commands];
    }
#endif

    /// <summary>Finds the first element of a type in the visual tree below an element.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="root">The root.</param>
    /// <returns>The element, or null.</returns>
    internal static T? Find<T>(DependencyObject root)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found)
            {
                return found;
            }

            if (Find<T>(child) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }

    /// <summary>Creates a store over an empty stream.</summary>
    /// <returns>The store.</returns>
    internal static XmlStreamStore CreateStore() => new(new MemoryStream());

    /// <summary>Runs the background work of the dispatcher that is queued now, such as the loading of annotations.</summary>
    /// <param name="element">An element of the dispatcher.</param>
    internal static void RunBackground(DependencyObject element)
    {
        DispatcherFrame frame = new();
        _ = element.Dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.ContextIdle);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Runs the work of the dispatcher of the current thread that is queued now.</summary>
    internal static void RunDispatcher()
    {
        DispatcherFrame frame = new();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.ContextIdle);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Enables a service on a viewer with a new store and lets it load.</summary>
    /// <param name="service">The service.</param>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The store.</returns>
    internal static XmlStreamStore Enable(AnnotationService service, DependencyObject viewer)
    {
        var store = CreateStore();
        service.Enable(store);
        RunBackground(viewer);
        return store;
    }

    /// <summary>Selects characters of a paragraph of the test document.</summary>
    /// <param name="selection">The selection of the viewer.</param>
    /// <param name="paragraph">The index of the paragraph, 0 or 1.</param>
    /// <param name="start">The index of the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>The range that was selected.</returns>
    internal static TextRange SelectText(TextSelection selection, int paragraph, int start, int length)
    {
        var textStart = selection.Start.DocumentStart.GetNextInsertionPosition(LogicalDirection.Forward)!;
        if (paragraph == 1)
        {
            textStart = textStart.GetPositionAtOffset(FirstText.Length)!.GetNextInsertionPosition(LogicalDirection.Forward)!;
        }

        var from = textStart.GetPositionAtOffset(start)!;
        var to = textStart.GetPositionAtOffset(start + length)!;
        selection.Select(from, to);
        return new(from, to);
    }

    /// <summary>Writes the value of a segment item of a character range part for characters of the first paragraph.</summary>
    /// <param name="start">The index of the first character.</param>
    /// <param name="end">The index after the last character.</param>
    /// <returns>The start and end offset of the characters in the document.</returns>
    internal static string Segment(int start, int end) => $"{TextOffset + start},{TextOffset + end}";

    /// <summary>Reads the segments of the character range part of the last part of a locator.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <returns>The values of the segment items, in order.</returns>
    internal static List<string> Segments(Annotation annotation)
    {
        var part = FirstLocator(annotation).Parts[^1];
        List<string> segments = [];
        var count = int.Parse(part.NameValuePairs["Count"], CultureInfo.InvariantCulture);
        for (var i = 0; i < count; i++)
        {
            segments.Add(part.NameValuePairs[$"Segment{i}"]);
        }

        return segments;
    }

    /// <summary>Gets the offset of a position from the start of its document.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The offset in symbols.</returns>
    internal static int OffsetOf(TextPointer position) => position.DocumentStart.GetOffsetToPosition(position);

    /// <summary>Gets the first locator of the first anchor of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <returns>The locator.</returns>
    internal static ContentLocator FirstLocator(Annotation annotation) => (ContentLocator)annotation.Anchors[0].ContentLocators[0];

    /// <summary>Creates a locator with a data id part and a character range part.</summary>
    /// <param name="dataId">The data id.</param>
    /// <param name="segments">The values of the segment items.</param>
    /// <returns>The locator.</returns>
    internal static ContentLocator CreateLocator(string dataId, params string[] segments)
    {
        ContentLocatorPart idPart = new(new("DataId", BaseNamespace));
        idPart.NameValuePairs.Add("Value", dataId);
        ContentLocatorPart range = new(new XmlQualifiedName("CharacterRange", BaseNamespace));
        for (var i = 0; i < segments.Length; i++)
        {
            range.NameValuePairs.Add($"Segment{i}", segments[i]);
        }

        range.NameValuePairs.Add("Count", segments.Length.ToString(CultureInfo.InvariantCulture));
        ContentLocator locator = new();
        locator.Parts.Add(idPart);
        locator.Parts.Add(range);
        return locator;
    }

    /// <summary>Creates a highlight annotation with a locator.</summary>
    /// <param name="dataId">The data id.</param>
    /// <param name="segments">The values of the segment items.</param>
    /// <returns>The annotation.</returns>
    internal static Annotation CreateHighlight(string dataId, params string[] segments)
    {
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(CreateLocator(dataId, segments));
        Annotation annotation = new(new XmlQualifiedName("Highlight", BaseNamespace));
        annotation.Anchors.Add(anchor);
        return annotation;
    }

#if !NATIVE_WPF
    /// <summary>Records a visual and the visuals below it.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="drawing">The recording.</param>
    private static void Record(Visual visual, DrawingRecorder drawing)
    {
        visual.RenderDrawing(drawing);
        var count = VisualTreeHelper.GetChildrenCount(visual);
        for (var index = 0; index < count; index++)
        {
            Record((Visual)VisualTreeHelper.GetChild(visual, index), drawing);
        }
    }
#endif
}
