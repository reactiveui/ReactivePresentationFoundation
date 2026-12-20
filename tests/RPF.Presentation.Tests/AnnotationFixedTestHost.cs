// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
#if NATIVE_WPF
using System.Windows.Controls.Primitives;
#endif
using System.Windows.Annotations;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Builds the fixed documents, viewers and annotations that the annotation tests of fixed documents use.</summary>
internal static class AnnotationFixedTestHost
{
    /// <summary>The value of the segment item that covers the characters "AB" of the first line, as WPF writes it for an XPS document.</summary>
    internal const string FirstWord = "10,14,22,14";

    /// <summary>The name of the item of a locator part that holds a number or text.</summary>
    internal const string ValueItem = "Value";

    /// <summary>The name of the first segment item of a text locator part.</summary>
    internal const string SegmentItem = "Segment0";

    /// <summary>The width of a page.</summary>
    internal const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    internal const double PageHeight = 700;

    /// <summary>The width of the viewer.</summary>
    internal const double ViewerWidth = 1200;

    /// <summary>The height of the viewer.</summary>
    internal const double ViewerHeight = 600;

    /// <summary>The width of a letter of the font of the tests, 0.6 em.</summary>
    internal const double LetterWidth = 6;

    /// <summary>The distance that a measured value may be off, for the rounding of the glyph metrics.</summary>
    internal const double Tolerance = 0.5;

    /// <summary>The left edge of the text.</summary>
    internal const double Left = 10;

    /// <summary>The top of the first line.</summary>
    internal const double FirstLine = 10;

    /// <summary>The distance of the middle of a line of text from its top.</summary>
    internal const double MiddleOfLine = 5;

    /// <summary>The number of pages of the larger test document.</summary>
    internal const int TwoPages = 2;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The top of the second line of the first paragraph.</summary>
    private const double SecondLine = 24;

    /// <summary>The top of the second paragraph.</summary>
    private const double SecondParagraph = 100;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>Creates the fixed document of the tests: the first page has a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD", the second page has "EA BB".</summary>
    /// <param name="pages">The number of pages, 1 or 2.</param>
    /// <returns>The document.</returns>
    internal static FixedDocument CreateDocument(int pages)
    {
        var document = new FixedDocument();
        var first = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = first.Children.Add(CreateGlyphs("AB CD", FirstLine));
        _ = first.Children.Add(CreateGlyphs("EA", SecondLine));
        _ = first.Children.Add(CreateGlyphs("BB DD", SecondParagraph));
        _ = document.Pages.Add(new PageContent { Child = first });
        if (pages > 1)
        {
            var second = new FixedPage { Width = PageWidth, Height = PageHeight };
            _ = second.Children.Add(CreateGlyphs("EA BB", FirstLine));
            _ = document.Pages.Add(new PageContent { Child = second });
        }

        return document;
    }

    /// <summary>Hosts a viewer in a grid in an adorner decorator and lays it out.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The grid.</returns>
    internal static Grid HostViewer(DocumentViewer viewer)
    {
        var grid = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = grid.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(grid);
        return grid;
    }

    /// <summary>Lays out the grid that holds a viewer.</summary>
    /// <param name="grid">The grid.</param>
    internal static void Layout(Grid grid)
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            grid.InvalidateMeasure();
            grid.Measure(new(ViewerWidth, ViewerHeight));
            grid.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            grid.UpdateLayout();
        }
    }

#if !NATIVE_WPF
    /// <summary>Selects the text of the first line of the first page between two points by dragging the mouse.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="fromX">The distance of the first point from the left edge of the page.</param>
    /// <param name="toX">The distance of the second point from the left edge of the page.</param>
    internal static void Drag(DocumentViewer viewer, double fromX, double toX)
    {
        var page = ((FixedDocument)viewer.Document!).Pages[0].GetPageRoot(false)!;
        var from = page.TranslatePoint(new(fromX, FirstLine + MiddleOfLine), viewer);
        var to = page.TranslatePoint(new(toX, FirstLine + MiddleOfLine), viewer);
        viewer.DispatchPointerMoved(from);
        viewer.DispatchPointerPressed(from);
        viewer.DispatchPointerMoved(to);
        viewer.DispatchPointerReleased(to);
    }
#endif

    /// <summary>Selects all text of the document.</summary>
    /// <param name="viewer">The viewer.</param>
    internal static void SelectAll(DocumentViewer viewer) => ApplicationCommands.SelectAll.Execute(null, viewer);

    /// <summary>Creates an annotation like the ones that WPF writes for an XPS document.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="segment">The value of the segment item.</param>
    /// <param name="type">The name of the annotation type.</param>
    /// <returns>The annotation, a highlight by default.</returns>
    internal static Annotation CreateAnnotation(int page, string segment, string type = "Highlight")
    {
        ContentLocatorPart pagePart = new(new("PageNumber", Host.BaseNamespace));
        pagePart.NameValuePairs.Add(ValueItem, page.ToString(CultureInfo.InvariantCulture));
        ContentLocatorPart range = new(new XmlQualifiedName("FixedTextRange", Host.BaseNamespace));
        range.NameValuePairs.Add(SegmentItem, segment);
        range.NameValuePairs.Add("Count", "1");
        ContentLocator locator = new();
        locator.Parts.Add(pagePart);
        locator.Parts.Add(range);
        AnnotationResource anchor = new();
        anchor.ContentLocators.Add(locator);
        Annotation annotation = new(new XmlQualifiedName(type, Host.BaseNamespace));
        annotation.Anchors.Add(anchor);
        return annotation;
    }

    /// <summary>Finds the elements of a type in the visual tree.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="root">The root of the search.</param>
    /// <returns>The elements.</returns>
    internal static List<T> FindAll<T>(DependencyObject root)
        where T : DependencyObject
    {
        List<T> found = [];
        if (root is T match)
        {
            found.Add(match);
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            found.AddRange(FindAll<T>(VisualTreeHelper.GetChild(root, index)));
        }

        return found;
    }

    /// <summary>
    /// Gets the adorner layer that holds the highlights and the sticky notes of the pages of a viewer: the layer of the scroll content presenter around
    /// the pages when the viewer scrolls them, as in WPF, and the layer above the viewer otherwise.
    /// </summary>
    /// <param name="viewer">The viewer, which shows at least one page.</param>
    /// <returns>The adorner layer.</returns>
    internal static AdornerLayer PageLayer(FrameworkElement viewer) => AdornerLayer.GetAdornerLayer(FindAll<DocumentPageView>(viewer)[0])!;

#if !NATIVE_WPF
    /// <summary>Records the drawing of a visual and collects the rectangles that are filled with a colour.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="color">The colour.</param>
    /// <returns>The rectangles.</returns>
    internal static List<RectangleDrawCommand> Highlighted(Visual visual, Color color)
    {
        List<RectangleDrawCommand> matches = [];
        foreach (var command in Host.Draw(visual))
        {
            if (command is RectangleDrawCommand { Brush: SolidColorBrush brush } rectangle && brush.Color == color)
            {
                matches.Add(rectangle);
            }
        }

        return matches;
    }
#endif

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double top)
    {
        // The origin is set, as in an XPS page: WPF orders the text of glyphs with no origin by a box of NaN coordinates.
        var glyphs = new Glyphs
        {
            FontUri = GlyphsFontFixture.Source,
            UnicodeString = text,
            FontRenderingEmSize = Em,
            Fill = Brushes.Black,
            OriginX = 0,
            OriginY = new GlyphTypeface(GlyphsFontFixture.Source).Baseline * Em,
        };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }
}
