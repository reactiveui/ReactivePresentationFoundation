// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Presentation.Tests;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Reads the text of a fixed document in a document viewer through the text pattern of the in-process UI Automation client.</summary>
[NotInParallel]
public sealed class FixedDocumentTextPatternTests
{
    /// <summary>The factor from a size to its half.</summary>
    private const double Half = 0.5;

    /// <summary>The width of a page.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 100;

    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The left edge of the text.</summary>
    private const double Left = 10;

    /// <summary>The top of the first line.</summary>
    private const double FirstLine = 10;

    /// <summary>The distance between the tops of the two lines of the first paragraph.</summary>
    private const double LinePitch = 14;

    /// <summary>The top of the second paragraph.</summary>
    private const double SecondParagraph = 60;

    /// <summary>Verifies the pattern of the viewer: the document range, the selection, the word around a point, and the rectangles of a range.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsAFixedDocumentThroughTheTextPattern()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaContentScene scene = new(new DocumentViewer { Document = BuildDocument() });
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var viewer = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Document));
            var pattern = (TextPattern)viewer.GetCurrentPattern(TextPattern.Pattern);
            var document = pattern.DocumentRange;
            var word = document.FindText("CD", false, false);
            var rectangles = word.GetBoundingRectangles();
            var inside = new Point(rectangles[0].Left + (rectangles[0].Width * Half), rectangles[0].Top + (rectangles[0].Height * Half));
            var atPoint = pattern.RangeFromPoint(inside);
            atPoint.ExpandToEnclosingUnit(TextUnit.Word);
            word.Select();
            var selected = pattern.GetSelection()[0].GetText(-1);
            var line = word.Clone();
            line.ExpandToEnclosingUnit(TextUnit.Line);
            var paragraph = word.Clone();
            _ = paragraph.Move(TextUnit.Paragraph, 1);
            var children = viewer.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ClassNameProperty, "Document"));
            return UiaFind.Join(
                document.GetText(-1).Replace("\r\n", "/", StringComparison.Ordinal),
                pattern.SupportedTextSelection,
                rectangles.Length,
                rectangles[0].Width > 0,
                atPoint.GetText(-1),
                selected,
                line.GetText(-1),
                paragraph.GetText(-1),
                pattern.GetVisibleRanges().Length,
                children.Count,
                document.GetEnclosingElement() == viewer);
        });

        await Assert.That(result).IsEqualTo("AB CD EA/BB DD|Single|1|True|CD |CD|AB CD|BB DD|1|1|True");
    }

    /// <summary>Creates a document of one page: a paragraph of two lines, "AB CD" and "EA", and a second paragraph "BB DD".</summary>
    /// <returns>The document.</returns>
    private static FixedDocument BuildDocument()
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(CreateGlyphs("AB CD", FirstLine));
        _ = page.Children.Add(CreateGlyphs("EA", FirstLine + LinePitch));
        _ = page.Children.Add(CreateGlyphs("BB DD", SecondParagraph));
        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        return document;
    }

    /// <summary>Creates a glyphs element of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <param name="top">The top edge.</param>
    /// <returns>The element.</returns>
    private static Glyphs CreateGlyphs(string text, double top)
    {
        var glyphs = new Glyphs { FontUri = GlyphsFontFixture.Source, UnicodeString = text, FontRenderingEmSize = Em, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, Left);
        FixedPage.SetTop(glyphs, top);
        return glyphs;
    }
}
