// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Media;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using Host = RPF.Presentation.Tests.AnnotationTestHost;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the pointer on the part of a figure that lies over a neighbouring column of a page: it finds the text of the figure and selects it.</summary>
[NotInParallel]
public sealed class FlowFigureHitTestTests
{
    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The width of the pages of two columns.</summary>
    private const double PageWidth = 200;

    /// <summary>The width of a figure that reaches fifty pixels into the second column.</summary>
    private const double WideFigure = 150;

    /// <summary>The height of a figure of two lines.</summary>
    private const double TwoLineFigure = 28;

    /// <summary>The number of lines of the text that follows the figure.</summary>
    private const int FollowingLines = 6;

    /// <summary>The distance from the left edge of the figure to the point over its part in the second column.</summary>
    private const double PartDistance = 125;

    /// <summary>The distance from the left edge of the text to the point just inside it.</summary>
    private const double InsideGap = 1;

    /// <summary>The vertical distance from the top of the figure to the middle of its first line.</summary>
    private const double HalfLine = 7;

    /// <summary>The text of the content of the figure.</summary>
    private const string FigureText = "ab";

    /// <summary>A word of fourteen characters, which covers the part of the figure in the second column.</summary>
    private const string LongFigureWord = "abcdefghijklmn";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A drag from the part of the figure in the second column to the left edge of its text selects the text of the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADragFromThePartInTheNextColumnSelectsTheFigureText()
    {
        var viewer = CreateViewer();
        var first = Columns(viewer)[0];
        var part = first.TranslatePoint(new(PartDistance, HalfLine), viewer);
        var edge = first.TranslatePoint(new(InsideGap, HalfLine), viewer);

        viewer.DispatchPointerMoved(part);
        viewer.DispatchPointerPressed(part);
        viewer.DispatchPointerMoved(edge);
        viewer.DispatchPointerReleased(edge);

        await Assert.That(viewer.Selection.Text).IsEqualTo(FigureText);
    }

    /// <summary>A drag from the left edge of the text of the figure to the part of the figure in the second column selects the text of the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADragToThePartInTheNextColumnSelectsTheFigureText()
    {
        var viewer = CreateViewer();
        var first = Columns(viewer)[0];
        var part = first.TranslatePoint(new(PartDistance, HalfLine), viewer);
        var edge = first.TranslatePoint(new(InsideGap, HalfLine), viewer);

        viewer.DispatchPointerMoved(edge);
        viewer.DispatchPointerPressed(edge);
        viewer.DispatchPointerMoved(part);
        viewer.DispatchPointerReleased(part);

        await Assert.That(viewer.Selection.Text).IsEqualTo(FigureText);
    }

    /// <summary>A double click on the part of the figure in the second column selects the word of the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADoubleClickOnThePartInTheNextColumnSelectsTheFigureWord()
    {
        var viewer = CreateViewer(LongFigureWord);
        var first = Columns(viewer)[0];
        var part = first.TranslatePoint(new(PartDistance, HalfLine), viewer);

        viewer.DispatchPointerMoved(part);
        viewer.DispatchPointerPressed(part);
        viewer.DispatchPointerReleased(part);
        viewer.DispatchPointerPressed(part);
        viewer.DispatchPointerReleased(part);

        await Assert.That(viewer.Selection.Text.Trim()).IsEqualTo(LongFigureWord);
    }

    /// <summary>Creates a viewer whose pages hold two columns and a figure that reaches into the second one.</summary>
    /// <param name="text">The text of the figure.</param>
    /// <returns>The hosted viewer.</returns>
    private static FlowDocumentPageViewer CreateViewer(string text = FigureText)
    {
        var paragraph = new Paragraph { Margin = default, MinOrphanLines = 1, MinWidowLines = 1 };
        var figure = new Figure
        {
            Width = new(WideFigure),
            Height = new(TwoLineFigure),
            HorizontalAnchor = FigureHorizontalAnchor.ContentLeft,
            WrapDirection = WrapDirection.Both,
            Margin = default,
            Padding = default,
        };
        figure.Blocks.Add(TextParagraph(text));
        paragraph.Inlines.Add(figure);
        paragraph.Inlines.Add(new Run(Lines(FollowingLines, 'c')));
        var document = Document(paragraph);
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = 0;
        document.PagePadding = default;
        document.PageWidth = PageWidth;
        document.PageHeight = FourLinePage;
        return Host.Host(new FlowDocumentPageViewer { Document = document, IsInactiveSelectionHighlightEnabled = true });
    }

    /// <summary>Gets the text boxes that show the columns of the shown page.</summary>
    /// <param name="element">The viewer.</param>
    /// <returns>The text boxes, in the order of the columns.</returns>
    private static List<RichTextBox> Columns(DependencyObject element)
    {
        List<RichTextBox> boxes = [];
        CollectBoxes(element, boxes);
        return boxes;
    }

    /// <summary>Adds the text boxes below an element, without looking inside a text box.</summary>
    /// <param name="element">The element.</param>
    /// <param name="boxes">The list that receives the text boxes.</param>
    private static void CollectBoxes(DependencyObject element, List<RichTextBox> boxes)
    {
        if (element is RichTextBox box)
        {
            boxes.Add(box);
            return;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
        {
            CollectBoxes(VisualTreeHelper.GetChild(element, index), boxes);
        }
    }
}
#endif
